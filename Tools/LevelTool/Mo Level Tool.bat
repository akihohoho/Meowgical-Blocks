@echo off
rem Mở Level Tool bằng Chrome (hoặc Edge nếu máy không có Chrome). Cần Chrome/Edge để Lưu thẳng vào thư mục.
set "PAGE=%~dp0index.html"
if exist "%ProgramFiles%\Google\Chrome\Application\chrome.exe" (
  start "" "%ProgramFiles%\Google\Chrome\Application\chrome.exe" "%PAGE%"
) else if exist "%LOCALAPPDATA%\Google\Chrome\Application\chrome.exe" (
  start "" "%LOCALAPPDATA%\Google\Chrome\Application\chrome.exe" "%PAGE%"
) else (
  start "" msedge "%PAGE%"
)
