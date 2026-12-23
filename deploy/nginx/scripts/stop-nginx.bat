@echo off
setlocal
set "NGINX_HOME=C:\nginx"

if not exist "%NGINX_HOME%\nginx.exe" (
    echo [ERROR] nginx.exe not found at %NGINX_HOME%\nginx.exe
    exit /b 1
)

pushd "%NGINX_HOME%"
tasklist /FI "IMAGENAME eq nginx.exe" 2>NUL | find /I /N "nginx.exe" >NUL
if not "%ERRORLEVEL%"=="0" (
    echo [INFO] Nginx is not currently running.
    popd
    exit /b 0
)

echo [INFO] Requesting graceful shutdown (nginx -s quit)...
nginx.exe -s quit
timeout /t 3 /nobreak >NUL

tasklist /FI "IMAGENAME eq nginx.exe" 2>NUL | find /I /N "nginx.exe" >NUL
if "%ERRORLEVEL%"=="0" (
    echo [WARN] Nginx still running; sending fast stop (nginx -s stop)...
    nginx.exe -s stop
)

echo [OK] Nginx stopped.
popd
exit /b 0
