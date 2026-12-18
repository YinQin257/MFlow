@echo off
setlocal
set "HTTPS_PROXY=http://127.0.0.1:17891"
set "HTTP_PROXY=http://127.0.0.1:17891"
set "NO_PROXY=localhost,127.0.0.1,::1"
codex %*
