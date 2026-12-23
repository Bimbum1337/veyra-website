@echo off
setlocal
set "NGINX_HOME=C:\nginx"

if not exist "%NGINX_HOME%\nginx.exe" (
    echo [ERROR] nginx.exe not found at %NGINX_HOME%\nginx.exe
    exit /b 1
)

pushd "%NGINX_HOME%"
echo [INFO] Testing Nginx configuration...
nginx.exe -t
if errorlevel 1 (
    echo [ERROR] Configuration test failed. Reload aborted.
    popd
    exit /b 1
)

tasklist /FI "IMAGENAME eq nginx.exe" 2>NUL | find /I /N "nginx.exe" >NUL
if not "%ERRORLEVEL%"=="0" (
    echo [WARN] Nginx is not running. Starting Nginx instead...
    start "" /B "%NGINX_HOME%\nginx.exe"
    popd
    exit /b 0
)

echo [INFO] Reloading Nginx gracefully...
nginx.exe -s reload
if errorlevel 1 (
    echo [ERROR] Failed to reload Nginx.
    popd
    exit /b 1
)

echo [OK] Nginx reloaded successfully.
popd
exit /b 0
