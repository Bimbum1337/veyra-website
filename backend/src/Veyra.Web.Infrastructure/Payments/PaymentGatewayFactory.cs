using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.Extensions.Logging;
using Veyra.Web.Application.Common;
using Veyra.Web.Application.Interfaces;
using Veyra.Web.Domain.Models;

namespace Veyra.Web.Infrastructure.Payments;

/// <summary>
/// Multi-provider payment gateway adapter using IHttpClientFactory (per-request HttpRequestMessage)
/// and safe XDocument XML parsing for MaxiCard E-Pins.
/// Supports: stripe, paypal, fawaterk, coinpayments, hipopay, paymentwall, maxicard, hipocard.
/// </summary>
public sealed class PaymentGatewayFactory : IPaymentGatewayFactory
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly ILogger<PaymentGatewayFactory> _logger;

    public PaymentGatewayFactory(IHttpClientFactory httpFactory, ILogger<PaymentGatewayFactory> logger)
    {
        _httpFactory = httpFactory;
        _logger = logger;
    }

    public async Task<DonationInitResult> InitiateAsync(
        DonateProvider provider,
        DonateOrder order,
        DonatePackage package,
        string callbackUrl,
        string returnUrl,
        DonationInitRequest req,
        CancellationToken ct = default)
    {
        var cfg = ParseConfig(provider.ConfigJson);
        return provider.ProviderCode.ToLowerInvariant() switch
        {
            "maxicard" => await InitiateMaxiCardAsync(cfg, order, req, ct),
            "hipocard" => await InitiateHipoCardAsync(cfg, order, req, ct),
            "stripe" => await InitiateStripeAsync(cfg, order, package, returnUrl, ct),
            "paypal" => InitiatePayPal(cfg, order, package, callbackUrl, returnUrl),
            "fawaterk" => await InitiateFawaterkAsync(cfg, order, package, callbackUrl, returnUrl, ct),
            "coinpayments" => InitiateCoinPayments(cfg, order, package, callbackUrl, returnUrl),
            "hipopay" => InitiateHipoPay(cfg, order, package, callbackUrl, returnUrl),
            "paymentwall" => InitiatePaymentwall(cfg, order, package, returnUrl),
            _ => new DonationInitResult(order.OrderId, provider.ProviderCode, "Failed", null, "Unsupported payment provider.")
        };
    }

    public async Task<PaymentCallbackResult> VerifyCallbackAsync(
        DonateProvider provider,
        DonateOrder? order,
        IDictionary<string, string> queryOrForm,
        string rawBody,
        IDictionary<string, string> headers,
        CancellationToken ct = default)
    {
        var cfg = ParseConfig(provider.ConfigJson);
        return provider.ProviderCode.ToLowerInvariant() switch
        {
            "paypal" => await VerifyPayPalIpnAsync(cfg, rawBody, queryOrForm, ct),
            "fawaterk" => await VerifyFawaterkAsync(cfg, queryOrForm, rawBody, ct),
            "stripe" => VerifyStripeWebhook(cfg, rawBody, headers),
            "coinpayments" => VerifyCoinPaymentsIpn(cfg, rawBody, queryOrForm, headers),
            "hipopay" => VerifyHipoPayCallback(cfg, queryOrForm),
            "paymentwall" => VerifyPaymentwallPingback(cfg, queryOrForm),
            _ => new PaymentCallbackResult(false, null, null, null, "Provider does not support async callbacks.")
        };
    }

    private async Task<DonationInitResult> InitiateMaxiCardAsync(
        Dictionary<string, string> cfg,
        DonateOrder order,
        DonationInitRequest req,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.EpinCode) || string.IsNullOrWhiteSpace(req.EpinPassword))
            return new DonationInitResult(order.OrderId, "maxicard", "Failed", null, "E-Pin code and password are required.");

        var apiKey = GetCfg(cfg, "apiKey");
        var apiSecret = GetCfg(cfg, "apiSecret");
        if (string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(apiSecret))
            return new DonationInitResult(order.OrderId, "maxicard", "Failed", null, "MaxiCard is not configured.");

        var xmlPayload = new XDocument(
            new XElement("APIRequest",
                new XElement("params",
                    new XElement("cmd", "epin_yukle"),
                    new XElement("username", apiKey),
                    new XElement("password", apiSecret),
                    new XElement("epin_code", req.EpinCode.Trim()),
                    new XElement("epin_pass", req.EpinPassword.Trim()),
                    new XElement("order_id", order.OrderId.ToString("N"))))).ToString(SaveOptions.DisableFormatting);

        try
        {
            using var client = _httpFactory.CreateClient("payments");
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://www.maxigame.org/epin/yukle.php")
            {
                Content = new FormUrlEncodedContent(new[] { new KeyValuePair<string, string>("data", xmlPayload) })
            };
            using var response = await client.SendAsync(request, ct);
            var body = await response.Content.ReadAsStringAsync(ct);

            var doc = XDocument.Parse(body);
            var result = doc.Descendants("durum").FirstOrDefault()?.Value?.Trim();
            if (result == "ok")
            {
                return new DonationInitResult(order.OrderId, "maxicard", "Completed", null, "E-Pin redeemed successfully.");
            }
            var msg = doc.Descendants("mesaj").FirstOrDefault()?.Value ?? "Invalid E-Pin code or password.";
            return new DonationInitResult(order.OrderId, "maxicard", "Failed", null, msg);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "MaxiCard redemption failed for order {OrderId}", order.OrderId);
            return new DonationInitResult(order.OrderId, "maxicard", "Failed", null, "Failed to verify E-Pin with MaxiCard.");
        }
    }

    private async Task<DonationInitResult> InitiateHipoCardAsync(
        Dictionary<string, string> cfg,
        DonateOrder order,
        DonationInitRequest req,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(req.EpinCode))
            return new DonationInitResult(order.OrderId, "hipocard", "Failed", null, "HipoCard E-Pin code is required.");

        var apiKey = GetCfg(cfg, "apiKey");
        if (string.IsNullOrEmpty(apiKey))
            return new DonationInitResult(order.OrderId, "hipocard", "Failed", null, "HipoCard is not configured.");

        try
        {
            using var client = _httpFactory.CreateClient("payments");
            using var request = new HttpRequestMessage(HttpMethod.Post, GetCfg(cfg, "apiUrl", "https://api.hipocard.com/v1/redeem"))
            {
                Content = new StringContent(JsonSerializer.Serialize(new
                {
                    code = req.EpinCode.Trim(),
                    password = req.EpinPassword?.Trim(),
                    order_id = order.OrderId.ToString("N")
                }), Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            using var response = await client.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
                return new DonationInitResult(order.OrderId, "hipocard", "Failed", null, "HipoCard rejected the E-Pin.");

            return new DonationInitResult(order.OrderId, "hipocard", "Completed", null, "HipoCard E-Pin redeemed.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "HipoCard redemption failed for order {OrderId}", order.OrderId);
            return new DonationInitResult(order.OrderId, "hipocard", "Failed", null, "Failed to contact HipoCard.");
        }
    }

    private async Task<DonationInitResult> InitiateStripeAsync(
        Dictionary<string, string> cfg,
        DonateOrder order,
        DonatePackage package,
        string returnUrl,
        CancellationToken ct)
    {
        var secretKey = GetCfg(cfg, "secretKey");
        if (string.IsNullOrEmpty(secretKey))
            return new DonationInitResult(order.OrderId, "stripe", "Failed", null, "Stripe is not configured.");

        try
        {
            using var client = _httpFactory.CreateClient("payments");
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.stripe.com/v1/checkout/sessions")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["mode"] = "payment",
                    ["success_url"] = $"{returnUrl}&status=success",
                    ["cancel_url"] = $"{returnUrl}&status=cancel",
                    ["client_reference_id"] = order.OrderId.ToString(),
                    ["metadata[orderId]"] = order.OrderId.ToString(),
                    ["line_items[0][price_data][currency]"] = "usd",
                    ["line_items[0][price_data][product_data][name]"] = package.Name,
                    ["line_items[0][price_data][unit_amount]"] = ((int)Math.Round(package.AmountUsd * 100)).ToString(),
                    ["line_items[0][quantity]"] = "1"
                })
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secretKey);

            using var response = await client.SendAsync(request, ct);
            var json = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode)
                return new DonationInitResult(order.OrderId, "stripe", "Failed", null, "Stripe session creation failed.");

            using var doc = JsonDocument.Parse(json);
            var url = doc.RootElement.TryGetProperty("url", out var u) ? u.GetString() : null;
            return new DonationInitResult(order.OrderId, "stripe", "Pending", url, "Redirect to Stripe Checkout.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Stripe checkout init failed for order {OrderId}", order.OrderId);
            return new DonationInitResult(order.OrderId, "stripe", "Failed", null, "Stripe service unavailable.");
        }
    }

    private static DonationInitResult InitiatePayPal(
        Dictionary<string, string> cfg,
        DonateOrder order,
        DonatePackage package,
        string callbackUrl,
        string returnUrl)
    {
        var business = GetCfg(cfg, "businessEmail");
        if (string.IsNullOrEmpty(business))
            return new DonationInitResult(order.OrderId, "paypal", "Failed", null, "PayPal is not configured.");

        var sandbox = GetCfg(cfg, "sandbox") is "true" or "1";
        var host = sandbox ? "https://www.sandbox.paypal.com" : "https://www.paypal.com";
        var url = $"{host}/cgi-bin/webscr?cmd=_xclick"
                + $"&business={Uri.EscapeDataString(business)}"
                + $"&item_name={Uri.EscapeDataString(package.Name)}"
                + $"&amount={package.AmountUsd:F2}"
                + $"&currency_code=USD"
                + $"&custom={order.OrderId}"
                + $"&notify_url={Uri.EscapeDataString(callbackUrl)}"
                + $"&return={Uri.EscapeDataString(returnUrl)}";

        return new DonationInitResult(order.OrderId, "paypal", "Pending", url, "Redirect to PayPal.");
    }

    private async Task<DonationInitResult> InitiateFawaterkAsync(
        Dictionary<string, string> cfg,
        DonateOrder order,
        DonatePackage package,
        string callbackUrl,
        string returnUrl,
        CancellationToken ct)
    {
        var apiKey = GetCfg(cfg, "apiKey");
        if (string.IsNullOrEmpty(apiKey))
            return new DonationInitResult(order.OrderId, "fawaterk", "Failed", null, "Fawaterk is not configured.");

        var baseUrl = GetCfg(cfg, "apiUrl", "https://app.fawaterk.com/api/v2/createInvoiceLink");
        try
        {
            using var client = _httpFactory.CreateClient("payments");
            using var request = new HttpRequestMessage(HttpMethod.Post, baseUrl)
            {
                Content = new StringContent(JsonSerializer.Serialize(new
                {
                    cartTotal = package.AmountUsd,
                    currency = "USD",
                    cartItems = new[] { new { name = package.Name, price = package.AmountUsd, quantity = 1 } },
                    redirectionUrls = new { successUrl = returnUrl, failUrl = returnUrl, pendingUrl = returnUrl },
                    payLoad = new { orderId = order.OrderId }
                }), Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            using var response = await client.SendAsync(request, ct);
            var json = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode)
                return new DonationInitResult(order.OrderId, "fawaterk", "Failed", null, "Fawaterk invoice creation failed.");

            using var doc = JsonDocument.Parse(json);
            var url = doc.RootElement.TryGetProperty("data", out var data) && data.TryGetProperty("url", out var u)
                ? u.GetString()
                : null;
            return new DonationInitResult(order.OrderId, "fawaterk", "Pending", url, "Redirect to Fawaterk.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fawaterk init failed for order {OrderId}", order.OrderId);
            return new DonationInitResult(order.OrderId, "fawaterk", "Failed", null, "Fawaterk service unavailable.");
        }
    }

    private static DonationInitResult InitiateCoinPayments(
        Dictionary<string, string> cfg,
        DonateOrder order,
        DonatePackage package,
        string callbackUrl,
        string returnUrl)
    {
        var merchant = GetCfg(cfg, "merchantId");
        if (string.IsNullOrEmpty(merchant))
            return new DonationInitResult(order.OrderId, "coinpayments", "Failed", null, "CoinPayments is not configured.");

        var url = $"https://www.coinpayments.net/index.php?cmd=_pay&reset=1&merchant={Uri.EscapeDataString(merchant)}"
                + $"&currency=USD&amountf={package.AmountUsd:F2}"
                + $"&item_name={Uri.EscapeDataString(package.Name)}"
                + $"&custom={order.OrderId}"
                + $"&ipn_url={Uri.EscapeDataString(callbackUrl)}"
                + $"&success_url={Uri.EscapeDataString(returnUrl)}";

        return new DonationInitResult(order.OrderId, "coinpayments", "Pending", url, "Redirect to CoinPayments.");
    }

    private static DonationInitResult InitiateHipoPay(
        Dictionary<string, string> cfg,
        DonateOrder order,
        DonatePackage package,
        string callbackUrl,
        string returnUrl)
    {
        var endpoint = GetCfg(cfg, "checkoutUrl");
        if (string.IsNullOrEmpty(endpoint))
            return new DonationInitResult(order.OrderId, "hipopay", "Failed", null, "HipoPay is not configured.");

        var url = $"{endpoint}?orderId={order.OrderId}&amount={package.AmountUsd:F2}&callback={Uri.EscapeDataString(callbackUrl)}&return={Uri.EscapeDataString(returnUrl)}";
        return new DonationInitResult(order.OrderId, "hipopay", "Pending", url, "Redirect to HipoPay.");
    }

    private static DonationInitResult InitiatePaymentwall(
        Dictionary<string, string> cfg,
        DonateOrder order,
        DonatePackage package,
        string returnUrl)
    {
        var projectKey = GetCfg(cfg, "projectKey");
        if (string.IsNullOrEmpty(projectKey))
            return new DonationInitResult(order.OrderId, "paymentwall", "Failed", null, "Paymentwall is not configured.");

        var widget = GetCfg(cfg, "widget", "p1_1");
        var url = $"https://api.paymentwall.com/api/ps/?key={Uri.EscapeDataString(projectKey)}"
                + $"&uid={order.UserJid}&widget={Uri.EscapeDataString(widget)}"
                + $"&amount={package.AmountUsd:F2}&currencyCode=USD"
                + $"&ag_external_id={order.OrderId}"
                + $"&success_url={Uri.EscapeDataString(returnUrl)}";

        return new DonationInitResult(order.OrderId, "paymentwall", "Pending", url, "Redirect to Paymentwall.");
    }

    private async Task<PaymentCallbackResult> VerifyPayPalIpnAsync(
        Dictionary<string, string> cfg,
        string rawBody,
        IDictionary<string, string> form,
        CancellationToken ct)
    {
        var sandbox = GetCfg(cfg, "sandbox") is "true" or "1";
        var verifyUrl = sandbox
            ? "https://ipnpb.sandbox.paypal.com/cgi-bin/webscr"
            : "https://ipnpb.paypal.com/cgi-bin/webscr";

        try
        {
            using var client = _httpFactory.CreateClient("payments");
            using var request = new HttpRequestMessage(HttpMethod.Post, verifyUrl)
            {
                Content = new StringContent($"cmd=_notify-validate&{rawBody}", Encoding.ASCII, "application/x-www-form-urlencoded")
            };
            using var response = await client.SendAsync(request, ct);
            var verifyText = (await response.Content.ReadAsStringAsync(ct)).Trim();

            if (!string.Equals(verifyText, "VERIFIED", StringComparison.Ordinal))
                return new PaymentCallbackResult(false, null, null, null, "PayPal IPN verification failed.");

            form.TryGetValue("payment_status", out var status);
            if (!string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase))
                return new PaymentCallbackResult(false, null, null, null, $"Payment status is '{status}'.");

            form.TryGetValue("custom", out var orderId);
            form.TryGetValue("txn_id", out var txnId);
            form.TryGetValue("mc_gross", out var amountStr);
            decimal.TryParse(amountStr, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var amt);

            return new PaymentCallbackResult(true, orderId, txnId, amt, "Verified");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PayPal IPN verify exception.");
            return new PaymentCallbackResult(false, null, null, null, "PayPal verification error.");
        }
    }

    private async Task<PaymentCallbackResult> VerifyFawaterkAsync(
        Dictionary<string, string> cfg,
        IDictionary<string, string> queryOrForm,
        string rawBody,
        CancellationToken ct)
    {
        var apiKey = GetCfg(cfg, "apiKey");
        if (string.IsNullOrEmpty(apiKey))
            return new PaymentCallbackResult(false, null, null, null, "Fawaterk API key missing.");

        string? invoiceId = null;
        if (queryOrForm.TryGetValue("invoice_id", out var id)) invoiceId = id;
        if (string.IsNullOrWhiteSpace(invoiceId) && !string.IsNullOrWhiteSpace(rawBody))
        {
            try
            {
                using var doc = JsonDocument.Parse(rawBody);
                if (doc.RootElement.TryGetProperty("invoice_id", out var inv))
                    invoiceId = inv.ToString();
            }
            catch { }
        }

        if (string.IsNullOrWhiteSpace(invoiceId))
            return new PaymentCallbackResult(false, null, null, null, "Missing Fawaterk invoice_id.");

        try
        {
            using var client = _httpFactory.CreateClient("payments");
            using var request = new HttpRequestMessage(HttpMethod.Get, $"https://app.fawaterk.com/api/v2/getInvoiceData/{Uri.EscapeDataString(invoiceId)}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            using var response = await client.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
                return new PaymentCallbackResult(false, null, null, null, "Fawaterk invoice lookup failed.");

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var data = doc.RootElement.GetProperty("data");
            var paid = data.TryGetProperty("paid", out var p) && p.ValueKind == JsonValueKind.Number && p.GetInt32() == 1;
            if (!paid)
                return new PaymentCallbackResult(false, null, invoiceId, null, "Invoice is not paid yet.");

            string? orderId = null;
            if (data.TryGetProperty("payLoad", out var pl) && pl.TryGetProperty("orderId", out var o))
                orderId = o.GetString();

            return new PaymentCallbackResult(true, orderId, invoiceId, null, "Verified");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fawaterk verification failed for invoice {InvoiceId}", invoiceId);
            return new PaymentCallbackResult(false, null, invoiceId, null, "Fawaterk verification error.");
        }
    }

    private static PaymentCallbackResult VerifyStripeWebhook(
        Dictionary<string, string> cfg,
        string rawBody,
        IDictionary<string, string> headers)
    {
        var webhookSecret = GetCfg(cfg, "webhookSecret");
        if (string.IsNullOrEmpty(webhookSecret))
            return new PaymentCallbackResult(false, null, null, null, "Stripe webhook secret not configured.");

        if (!headers.TryGetValue("Stripe-Signature", out var sigHeader) || string.IsNullOrWhiteSpace(sigHeader))
            return new PaymentCallbackResult(false, null, null, null, "Missing Stripe-Signature header.");

        var parts = sigHeader.Split(',').Select(p => p.Split('=', 2)).Where(kv => kv.Length == 2)
            .ToDictionary(kv => kv[0].Trim(), kv => kv[1].Trim(), StringComparer.OrdinalIgnoreCase);

        if (!parts.TryGetValue("t", out var timestamp) || !parts.TryGetValue("v1", out var v1))
            return new PaymentCallbackResult(false, null, null, null, "Invalid Stripe-Signature format.");

        var signedPayload = $"{timestamp}.{rawBody}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(webhookSecret));
        var computed = Convert.ToHexStringLower(hmac.ComputeHash(Encoding.UTF8.GetBytes(signedPayload)));
        if (!SecurityHelpers.FixedTimeEqualsIgnoreCase(computed, v1))
            return new PaymentCallbackResult(false, null, null, null, "Stripe signature mismatch.");

        try
        {
            using var doc = JsonDocument.Parse(rawBody);
            var type = doc.RootElement.GetProperty("type").GetString();
            if (type != "checkout.session.completed")
                return new PaymentCallbackResult(false, null, null, null, $"Ignored Stripe event '{type}'.");

            var obj = doc.RootElement.GetProperty("data").GetProperty("object");
            var orderId = obj.TryGetProperty("client_reference_id", out var cr) ? cr.GetString() : null;
            var extId = obj.TryGetProperty("id", out var sid) ? sid.GetString() : null;
            return new PaymentCallbackResult(true, orderId, extId, null, "Verified");
        }
        catch
        {
            return new PaymentCallbackResult(false, null, null, null, "Malformed Stripe webhook payload.");
        }
    }

    private static PaymentCallbackResult VerifyCoinPaymentsIpn(
        Dictionary<string, string> cfg,
        string rawBody,
        IDictionary<string, string> form,
        IDictionary<string, string> headers)
    {
        var ipnSecret = GetCfg(cfg, "ipnSecret");
        if (string.IsNullOrEmpty(ipnSecret))
            return new PaymentCallbackResult(false, null, null, null, "CoinPayments IPN secret missing.");

        if (!headers.TryGetValue("HMAC", out var hmacHeader) || string.IsNullOrWhiteSpace(hmacHeader))
            return new PaymentCallbackResult(false, null, null, null, "Missing CoinPayments HMAC header.");

        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(ipnSecret));
        var computed = Convert.ToHexStringLower(hmac.ComputeHash(Encoding.UTF8.GetBytes(rawBody)));
        if (!SecurityHelpers.FixedTimeEqualsIgnoreCase(computed, hmacHeader))
            return new PaymentCallbackResult(false, null, null, null, "CoinPayments HMAC mismatch.");

        form.TryGetValue("status", out var statusStr);
        if (!int.TryParse(statusStr, out var status) || status < 100)
            return new PaymentCallbackResult(false, null, null, null, "CoinPayments transaction not complete.");

        form.TryGetValue("custom", out var orderId);
        form.TryGetValue("txn_id", out var txnId);
        return new PaymentCallbackResult(true, orderId, txnId, null, "Verified");
    }

    private static PaymentCallbackResult VerifyHipoPayCallback(
        Dictionary<string, string> cfg,
        IDictionary<string, string> form)
    {
        var secret = GetCfg(cfg, "secretKey");
        if (string.IsNullOrEmpty(secret))
            return new PaymentCallbackResult(false, null, null, null, "HipoPay secret missing.");

        form.TryGetValue("orderId", out var orderId);
        form.TryGetValue("status", out var status);
        form.TryGetValue("signature", out var sig);

        if (string.IsNullOrEmpty(orderId) || string.IsNullOrEmpty(sig))
            return new PaymentCallbackResult(false, null, null, null, "Missing HipoPay parameters.");

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var expected = Convert.ToHexStringLower(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{orderId}:{status}")));
        if (!SecurityHelpers.FixedTimeEqualsIgnoreCase(expected, sig))
            return new PaymentCallbackResult(false, null, null, null, "HipoPay signature mismatch.");

        return string.Equals(status, "paid", StringComparison.OrdinalIgnoreCase)
            ? new PaymentCallbackResult(true, orderId, orderId, null, "Verified")
            : new PaymentCallbackResult(false, orderId, orderId, null, "Payment not completed.");
    }

    private static PaymentCallbackResult VerifyPaymentwallPingback(
        Dictionary<string, string> cfg,
        IDictionary<string, string> query)
    {
        var secret = GetCfg(cfg, "secretKey");
        if (string.IsNullOrEmpty(secret))
            return new PaymentCallbackResult(false, null, null, null, "Paymentwall secret missing.");

        if (!query.TryGetValue("sig", out var sig) || string.IsNullOrWhiteSpace(sig))
            return new PaymentCallbackResult(false, null, null, null, "Missing Paymentwall signature.");

        var sorted = query
            .Where(kv => !string.Equals(kv.Key, "sig", StringComparison.OrdinalIgnoreCase))
            .OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => $"{kv.Key}={kv.Value}");

        var baseStr = string.Concat(sorted) + secret;
        var expected = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(baseStr)));
        if (!SecurityHelpers.FixedTimeEqualsIgnoreCase(expected, sig))
            return new PaymentCallbackResult(false, null, null, null, "Paymentwall signature mismatch.");

        query.TryGetValue("goodsid", out var orderId);
        query.TryGetValue("ref", out var refId);
        return new PaymentCallbackResult(true, orderId, refId, null, "Verified");
    }

    private static Dictionary<string, string> ParseConfig(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var doc = JsonDocument.Parse(json);
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var prop in doc.RootElement.EnumerateObject())
                dict[prop.Name] = prop.Value.ToString();
            return dict;
        }
        catch
        {
            return new(StringComparer.OrdinalIgnoreCase);
        }
    }

    private static string GetCfg(Dictionary<string, string> cfg, string key, string fallback = "") =>
        cfg.TryGetValue(key, out var val) ? val : fallback;
}
