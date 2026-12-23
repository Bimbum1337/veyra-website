-- =============================================================================
-- 01_veyra_web_schema.sql
-- Veyra Online (play-veyra.online) Web Schema & Initial Seed (ShardId = 323)
-- Idempotent: safe to re-run at any time.
-- =============================================================================

USE SILKROAD_R_VANGUARD;
GO

SET NOCOUNT ON;

-- ---------------------------------------------------------------------------
-- 1. Web.Setting — Key/value website settings (per shard)
-- ---------------------------------------------------------------------------
IF OBJECT_ID(N'Web.Setting', N'U') IS NULL
BEGIN
    CREATE TABLE Web.Setting (
        ShardId      smallint      NOT NULL,
        SettingKey   nvarchar(100) NOT NULL,
        SettingValue nvarchar(max) NOT NULL,
        UpdatedAtUtc datetime2(3)  NOT NULL CONSTRAINT DF_Web_Setting_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Web_Setting PRIMARY KEY (ShardId, SettingKey)
    );
END;

-- ---------------------------------------------------------------------------
-- 2. Web.RankingTab — Whitelisted ranking tabs (ZERO raw SqlQuery column!)
-- ---------------------------------------------------------------------------
IF OBJECT_ID(N'Web.RankingTab', N'U') IS NULL
BEGIN
    CREATE TABLE Web.RankingTab (
        TabId       int IDENTITY(1,1) NOT NULL,
        ShardId     smallint          NOT NULL,
        Code        varchar(40)       NOT NULL,
        Title       nvarchar(80)      NOT NULL,
        IconKey     varchar(40)       NOT NULL,
        SortOrder   int               NOT NULL CONSTRAINT DF_Web_RankingTab_SortOrder DEFAULT (0),
        IsEnabled   bit               NOT NULL CONSTRAINT DF_Web_RankingTab_IsEnabled DEFAULT (1),
        CONSTRAINT PK_Web_RankingTab PRIMARY KEY (TabId),
        CONSTRAINT UQ_Web_RankingTab_ShardCode UNIQUE (ShardId, Code)
    );
END;

-- ---------------------------------------------------------------------------
-- 3. Web.DonateProvider — Payment gateway configuration & Silk packages
-- ---------------------------------------------------------------------------
IF OBJECT_ID(N'Web.DonateProvider', N'U') IS NULL
BEGIN
    CREATE TABLE Web.DonateProvider (
        ShardId      smallint      NOT NULL,
        ProviderCode varchar(40)   NOT NULL,
        DisplayName  nvarchar(80)  NOT NULL,
        IsEnabled    bit           NOT NULL CONSTRAINT DF_Web_DonateProvider_IsEnabled DEFAULT (0),
        SortOrder    int           NOT NULL CONSTRAINT DF_Web_DonateProvider_SortOrder DEFAULT (0),
        ConfigJson   nvarchar(max) NOT NULL CONSTRAINT DF_Web_DonateProvider_Config DEFAULT (N'{}'),
        PackagesJson nvarchar(max) NOT NULL CONSTRAINT DF_Web_DonateProvider_Packages DEFAULT (N'[]'),
        UpdatedAtUtc datetime2(3)  NOT NULL CONSTRAINT DF_Web_DonateProvider_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Web_DonateProvider PRIMARY KEY (ShardId, ProviderCode)
    );
END;

-- ---------------------------------------------------------------------------
-- 4. Web.DonateOrder — Idempotent payment order ledger
-- ---------------------------------------------------------------------------
IF OBJECT_ID(N'Web.DonateOrder', N'U') IS NULL
BEGIN
    CREATE TABLE Web.DonateOrder (
        OrderId        uniqueidentifier NOT NULL CONSTRAINT DF_Web_DonateOrder_OrderId DEFAULT (NEWID()),
        ShardId        smallint         NOT NULL,
        UserJid        int              NOT NULL,
        ProviderCode   varchar(40)      NOT NULL,
        ExternalId     nvarchar(128)    NULL,
        PackageId      varchar(64)      NOT NULL,
        AmountUsd      decimal(12,2)    NOT NULL,
        SilkAmount     int              NOT NULL,
        BonusSilk      int              NOT NULL CONSTRAINT DF_Web_DonateOrder_BonusSilk DEFAULT (0),
        Status         varchar(24)      NOT NULL CONSTRAINT DF_Web_DonateOrder_Status DEFAULT ('Pending'),
        CreatedAtUtc   datetime2(3)     NOT NULL CONSTRAINT DF_Web_DonateOrder_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CompletedAtUtc datetime2(3)     NULL,
        CONSTRAINT PK_Web_DonateOrder PRIMARY KEY (OrderId)
    );
    CREATE UNIQUE INDEX UX_Web_DonateOrder_ProviderExternal
        ON Web.DonateOrder (ProviderCode, ExternalId)
        WHERE ExternalId IS NOT NULL;
    CREATE INDEX IX_Web_DonateOrder_ShardUser
        ON Web.DonateOrder (ShardId, UserJid, CreatedAtUtc DESC);
END;

-- ---------------------------------------------------------------------------
-- 5. Web.ResellerLog — Audit log for reseller Silk transfers
-- ---------------------------------------------------------------------------
IF OBJECT_ID(N'Web.ResellerLog', N'U') IS NULL
BEGIN
    CREATE TABLE Web.ResellerLog (
        LogId          bigint IDENTITY(1,1) NOT NULL,
        ShardId        smallint             NOT NULL,
        ResellerJid    int                  NOT NULL,
        TargetJid      int                  NOT NULL,
        TargetCharName nvarchar(64)         NOT NULL,
        SilkAmount     int                  NOT NULL,
        Note           nvarchar(256)        NULL,
        CreatedAtUtc   datetime2(3)         NOT NULL CONSTRAINT DF_Web_ResellerLog_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT PK_Web_ResellerLog PRIMARY KEY (LogId)
    );
    CREATE INDEX IX_Web_ResellerLog_ShardCreated
        ON Web.ResellerLog (ShardId, CreatedAtUtc DESC);
END;

-- ---------------------------------------------------------------------------
-- 6. Seed Veyra Online (ShardId = 323) defaults (Idempotent MERGE)
-- ---------------------------------------------------------------------------
DECLARE @ShardId smallint = 323;
DECLARE @OpId int = 2;

MERGE Web.Setting AS t
USING (VALUES
    (@ShardId, N'ServerName',      N'Veyra Online'),
    (@ShardId, N'ServerTagline',   N'Imperial Silkroad — Cap 130 CH & EU'),
    (@ShardId, N'ServerCap',       N'130'),
    (@ShardId, N'ServerRaces',     N'CH & EU'),
    (@ShardId, N'ServerDomain',    N'play-veyra.online'),
    (@ShardId, N'ExpRate',         N'3x / 2x'),
    (@ShardId, N'DropRate',        N'5x'),
    (@ShardId, N'GoldRate',        N'3x'),
    (@ShardId, N'AlchemyRate',     N'Custom Balanced'),
    (@ShardId, N'DiscordUrl',      N'https://discord.gg/veyra'),
    (@ShardId, N'BetaModeBanner',  N'Beta Phase Active — Start Lv.1 & Use the Beta Mode Window in-game!'),
    (@ShardId, N'MaintenanceMode', N'false'),
    (@ShardId, N'TeaserMode',      N'false'),
    (@ShardId, N'LaunchDateUtc',   N'2026-12-31T18:00:00Z')
) AS s(ShardId, SettingKey, SettingValue)
ON t.ShardId = s.ShardId AND t.SettingKey = s.SettingKey
WHEN NOT MATCHED THEN
    INSERT (ShardId, SettingKey, SettingValue) VALUES (s.ShardId, s.SettingKey, s.SettingValue);

MERGE Web.RankingTab AS t
USING (VALUES
    (@ShardId, 'itempoints',  N'Item Points',  'sword',     1, 1),
    (@ShardId, 'level',       N'Level',        'crown',     2, 1),
    (@ShardId, 'guild',       N'Guilds',       'shield',    3, 1),
    (@ShardId, 'union',       N'Unions',       'flag',      4, 1),
    (@ShardId, 'honor',       N'Honor League', 'medal',     5, 1),
    (@ShardId, 'job',         N'Job Rank',     'compass',   6, 1),
    (@ShardId, 'job_hunter',  N'Hunters',      'crosshair', 7, 1),
    (@ShardId, 'job_thief',   N'Thieves',      'skull',     8, 1),
    (@ShardId, 'unique',      N'Uniques',      'flame',     9, 1),
    (@ShardId, 'pvp',         N'PvP Kills',    'swords',   10, 1),
    (@ShardId, 'job_kills',   N'Job Kills',    'target',   11, 1),
    (@ShardId, 'survival',    N'Survival',     'trophy',   12, 1)
) AS s(ShardId, Code, Title, IconKey, SortOrder, IsEnabled)
ON t.ShardId = s.ShardId AND t.Code = s.Code
WHEN NOT MATCHED THEN
    INSERT (ShardId, Code, Title, IconKey, SortOrder, IsEnabled)
    VALUES (s.ShardId, s.Code, s.Title, s.IconKey, s.SortOrder, s.IsEnabled);

IF NOT EXISTS (SELECT 1 FROM Web.News WHERE ShardId = @ShardId)
BEGIN
    INSERT INTO Web.News (ShardId, Title, Summary, Content, Category, ImageUrl, PublishedAtUtc, ChangedAtUtc, ChangedByOperatorId)
    VALUES
    (@ShardId, N'Veyra Online Beta Phase Is Live',
     N'Start at Level 1 and open the new Beta Mode Window to jump straight to Lv.130, test +7 Full Blue gear, Alchemy rates, and the Item Mall.',
     N'<p>Welcome to the <strong>Veyra Online Beta Phase</strong> on Cap 130 (CH &amp; EU)!</p><p>All new characters start at <strong>Level 1</strong>. Open the blinking <strong>Beta Mode</strong> guide icon under your minimap anytime to:</p><ul><li>Jump instantly to <strong>Level 130</strong> with full stat points, SP, Gold, and maxed masteries/skills</li><li>Claim <strong>11DG–14DG</strong> gear strictly equalized at <strong>+7, 100% Stats, Full Blue</strong></li><li>Test Alchemy rates with <strong>Wheel of Fate / Fortune / Feather Pen</strong>, Enhancers, Magic Proof Stones, and Awakening Stones</li><li>Claim free <strong>Premium Silk</strong> to test the Item Mall (F10)</li></ul>',
     N'Announcement', '/assets/veyra/veyra_loading_alexandria.png', SYSUTCDATETIME(), SYSUTCDATETIME(), @OpId),
    (@ShardId, N'Cap 130 CH & EU — Balanced Hunter & Thief Job System',
     N'Classic Silkroad soul powered by the modern Unreal Engine client with Hunter vs Thief progression and active endgame regions.',
     N'<p>Veyra Online delivers a refined <strong>Cap 130 Chinese &amp; European</strong> experience featuring <strong>Alexandria, Baghdad, Jupiter Temple, and Phantom Desert</strong>.</p><p>Our custom Job System focuses exclusively on <strong>Hunter vs Thief</strong> rivalry with balanced job rewards, real-time leaderboards, and live Grand Bazaar consignment trading.</p>',
     N'Update', '/assets/veyra/veyra_loading_baghdad.png', DATEADD(hour, -12, SYSUTCDATETIME()), SYSUTCDATETIME(), @OpId),
    (@ShardId, N'Grand Bazaar, Fortress War & Live Tournaments',
     N'Browse live player consignment listings, track Fortress sovereignty, and compete in weekly PvP championships.',
     N'<p>Check the <strong>Grand Bazaar</strong> right from your browser to search live in-game consignment listings with authentic Silkroad item tooltips, white variance percentages, and blue stats.</p><p>Prepare your guild for <strong>Fortress War</strong> and register for scheduled PvP &amp; Unique tournaments directly in-game.</p>',
     N'Event', '/assets/veyra/veyra_loading_arena.png', DATEADD(day, -1, SYSUTCDATETIME()), SYSUTCDATETIME(), @OpId);
END;

IF NOT EXISTS (SELECT 1 FROM Web.DownloadLink WHERE ShardId = @ShardId)
BEGIN
    INSERT INTO Web.DownloadLink (ShardId, Title, Url, Tags, SizeBytes, Description, ImageUrl, CreatedAtUtc, ChangedAtUtc, ChangedByOperatorId)
    VALUES
    (@ShardId, N'Veyra Online Full Installer (Official CDN)',
     'https://dwclient.vanguard-r.online/VeyraSetup.exe', N'Official,Auto-Patch', 4509715660,
     N'Official installer with auto-patching launcher.', '/assets/veyra/veyra_loading_china.png', SYSUTCDATETIME(), SYSUTCDATETIME(), @OpId),
    (@ShardId, N'Mirror Download (Google Drive)',
     'https://play-veyra.online/download', N'Mirror,Direct', 4509715660,
     N'High-speed Google Drive mirror link.', '/assets/veyra/veyra_loading_europe.png', SYSUTCDATETIME(), SYSUTCDATETIME(), @OpId),
    (@ShardId, N'Mirror Download (Mega.nz)',
     'https://play-veyra.online/download', N'Mirror,Fast', 4509715660,
     N'Backup archive mirror for fast downloads.', '/assets/veyra/veyra_loading_phantom.png', SYSUTCDATETIME(), SYSUTCDATETIME(), @OpId);
END;

IF NOT EXISTS (SELECT 1 FROM Web.Page WHERE ShardId = @ShardId)
BEGIN
    INSERT INTO Web.Page (ShardId, Slug, Title, Content, IsActive, CreatedAtUtc, ChangedAtUtc, ChangedByOperatorId)
    VALUES
    (@ShardId, N'server-info', N'Server Info & Rates',
     N'<h2>Veyra Online — Cap 130 (CH &amp; EU)</h2><ul><li><strong>Race:</strong> Chinese &amp; European</li><li><strong>Level Cap:</strong> 130</li><li><strong>EXP Rate:</strong> 3x (101–120) / 2x (121–130)</li><li><strong>Drop Rate:</strong> 5x</li><li><strong>Gold Rate:</strong> 3x</li><li><strong>Active Degrees:</strong> 11DG – 14DG (15DG Disabled)</li><li><strong>Job System:</strong> Hunter vs Thief</li><li><strong>Client:</strong> Modern Unreal Engine 5.8 Client with Auto-Patcher</li></ul>',
     1, SYSUTCDATETIME(), SYSUTCDATETIME(), @OpId),
    (@ShardId, N'rules', N'Server Rules',
     N'<h2>Community &amp; Fair Play Rules</h2><ol><li>No third-party hacks, exploits, dupe attempts, or packet manipulation.</li><li>Respect staff and fellow players in global and public chats.</li><li>Bug abuse carries a permanent account ban — report issues responsibly to earn rewards.</li><li>Account sharing and real-money trading outside official channels are unsupported.</li></ol>',
     1, SYSUTCDATETIME(), SYSUTCDATETIME(), @OpId);
END;

DECLARE @SamplePackages nvarchar(max) = N'[{"id":"silk_500","name":"500 Silk","amountUsd":5.00,"silk":500,"bonus":0},{"id":"silk_1000","name":"1,000 Silk","amountUsd":10.00,"silk":1000,"bonus":100},{"id":"silk_2500","name":"2,500 Silk","amountUsd":25.00,"silk":2500,"bonus":400},{"id":"silk_5000","name":"5,000 Silk","amountUsd":50.00,"silk":5000,"bonus":1000},{"id":"silk_10000","name":"10,000 Silk","amountUsd":100.00,"silk":10000,"bonus":2500}]';

MERGE Web.DonateProvider AS t
USING (VALUES
    (@ShardId, 'stripe',       N'Stripe (Cards)', 0, 1, N'{}', @SamplePackages),
    (@ShardId, 'paypal',       N'PayPal',         0, 2, N'{}', @SamplePackages),
    (@ShardId, 'fawaterk',     N'Fawaterk',       0, 3, N'{}', @SamplePackages),
    (@ShardId, 'coinpayments', N'Crypto',         0, 4, N'{}', @SamplePackages),
    (@ShardId, 'hipopay',      N'HipoPay',        0, 5, N'{}', @SamplePackages),
    (@ShardId, 'paymentwall',  N'Paymentwall',    0, 6, N'{}', @SamplePackages),
    (@ShardId, 'maxicard',     N'MaxiCard E-Pin', 0, 7, N'{}', @SamplePackages),
    (@ShardId, 'hipocard',     N'HipoCard E-Pin', 0, 8, N'{}', @SamplePackages)
) AS s(ShardId, ProviderCode, DisplayName, IsEnabled, SortOrder, ConfigJson, PackagesJson)
ON t.ShardId = s.ShardId AND t.ProviderCode = s.ProviderCode
WHEN NOT MATCHED THEN
    INSERT (ShardId, ProviderCode, DisplayName, IsEnabled, SortOrder, ConfigJson, PackagesJson)
    VALUES (s.ShardId, s.ProviderCode, s.DisplayName, s.IsEnabled, s.SortOrder, s.ConfigJson, s.PackagesJson);

-- Update #2: Baghdad uniques (Merikh, Karkadann, Khulood) & authoritative Realm Rates
IF NOT EXISTS (SELECT 1 FROM World.UniqueHudEntry WHERE ShardId = @ShardId AND RefObjId = 40792)
    INSERT INTO World.UniqueHudEntry (ShardId, RefObjId, DisplayOrder, AccentColor, IsEnabled, Note, ChangedAtUtc)
    VALUES (@ShardId, 40792, 9, -23296, 1, N'MOB_ARABIA_MUSTAFA', SYSUTCDATETIME());

IF NOT EXISTS (SELECT 1 FROM World.UniqueHudEntry WHERE ShardId = @ShardId AND RefObjId = 40794)
    INSERT INTO World.UniqueHudEntry (ShardId, RefObjId, DisplayOrder, AccentColor, IsEnabled, Note, ChangedAtUtc)
    VALUES (@ShardId, 40794, 10, -48896, 1, N'MOB_ARABIA_KARKADANN', SYSUTCDATETIME());

IF NOT EXISTS (SELECT 1 FROM World.UniqueHudEntry WHERE ShardId = @ShardId AND RefObjId = 40793)
    INSERT INTO World.UniqueHudEntry (ShardId, RefObjId, DisplayOrder, AccentColor, IsEnabled, Note, ChangedAtUtc)
    VALUES (@ShardId, 40793, 11, -10496, 1, N'MOB_ARABIA_KHULOOD', SYSUTCDATETIME());

MERGE Web.Setting AS t
USING (VALUES
    (@ShardId, N'MasteryCap',  N'260'),
    (@ShardId, N'MaxDegree',   N'15D'),
    (@ShardId, N'AlchemyRate', N'Custom'),
    (@ShardId, N'ExpRate',     N'3x / 2x'),
    (@ShardId, N'DropRate',    N'5x'),
    (@ShardId, N'GoldRate',    N'3x'),
    (@ShardId, N'ServerCap',   N'130'),
    (@ShardId, N'ServerRaces', N'CH / EU')
) AS s(ShardId, SettingKey, SettingValue)
ON t.ShardId = s.ShardId AND t.SettingKey = s.SettingKey
WHEN MATCHED THEN
    UPDATE SET SettingValue = s.SettingValue, UpdatedAtUtc = SYSUTCDATETIME()
WHEN NOT MATCHED THEN
    INSERT (ShardId, SettingKey, SettingValue, UpdatedAtUtc)
    VALUES (s.ShardId, s.SettingKey, s.SettingValue, SYSUTCDATETIME());

SELECT 'Web.Setting' AS Tbl, COUNT(*) AS Cnt FROM Web.Setting WHERE ShardId = @ShardId
UNION ALL SELECT 'Web.RankingTab', COUNT(*) FROM Web.RankingTab WHERE ShardId = @ShardId
UNION ALL SELECT 'Web.News', COUNT(*) FROM Web.News WHERE ShardId = @ShardId
UNION ALL SELECT 'Web.DownloadLink', COUNT(*) FROM Web.DownloadLink WHERE ShardId = @ShardId
UNION ALL SELECT 'Web.Page', COUNT(*) FROM Web.Page WHERE ShardId = @ShardId
UNION ALL SELECT 'Web.DonateProvider', COUNT(*) FROM Web.DonateProvider WHERE ShardId = @ShardId;
GO
