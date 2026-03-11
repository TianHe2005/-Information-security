@echo off
echo 正在检查编译状态...
cd "c:\Users\zjr\Desktop\cs\信息安全"
dotnet build --verbosity minimal
if %ERRORLEVEL% EQU 0 (
    echo ✅ 编译成功！
) else (
    echo ❌ 编译失败，请检查错误信息
)
pause