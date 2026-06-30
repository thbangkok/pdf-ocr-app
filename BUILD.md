# Build Instructions

## Prerequisites
- .NET 8 SDK
- Python 3.10+
- PyInstaller (`pip install pyinstaller`)

## Step 1: Build Python OCR Engine

```bat
cd python
pip install -r requirements.txt
build.bat
```

Output: `python/dist/ocr_engine.exe`

Copy `ocr_engine.exe` to the output directory of the C# projects before running.

## Step 2: Build C# Projects

```bat
# CLI
dotnet publish src/PdfOcrApp.Cli -c Release -r win-x64 --self-contained -o publish/cli

# GUI
dotnet publish src/PdfOcrApp.Gui -c Release -r win-x64 --self-contained -o publish/gui
```

## Step 3: Copy ocr_engine.exe

```bat
copy python\dist\ocr_engine.exe publish\cli\
copy python\dist\ocr_engine.exe publish\gui\
```

## CLI Usage

```
pdfocrapp process --file invoice.pdf --output result.csv
pdfocrapp process --folder ./invoices --output result.csv --recursive
pdfocrapp template --list
pdfocrapp template --delete <id>
pdfocrapp inspect --file invoice.pdf
```

## Template Storage
Templates are stored as JSON files in the `templates/` folder next to the executable.
