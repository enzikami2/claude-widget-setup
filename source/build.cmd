@echo off
rem Builds the widget from source. Needs the .NET 9 SDK.
cd /d "%~dp0"
dotnet publish widget.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -o "%~dp0..\files\widget\bin\Release" --nologo
