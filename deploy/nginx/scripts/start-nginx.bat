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
    echo [ERROR] Configuration test failed. Nginx was NOT started.
    popd
    exit /b 1
)

tasklist /FI "IMAGENAME eq nginx.exe" 2>NUL | find /I /N "nginx.exe" >NUL
if "%ERRORLEVEL%"=="0" (
    echo [INFO] Nginx is already running. Use reload-nginx.bat to apply changes.
    popd
    exit /b 0
)

echo [INFO] Starting Nginx from %NGINX_HOME%...
start "" /B "%NGINX_HOME%\nginx.exe"
timeout /t 1 /nobreak >NUL
tasklist /FI "IMAGENAME eq nginx.exe"
popd
exit /b 0
