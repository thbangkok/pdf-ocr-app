@echo off
echo Building OCR Engine...
pip install -r requirements.txt
pyinstaller --onefile --name ocr_engine --hidden-import=easyocr --hidden-import=fitz --hidden-import=cv2 --hidden-import=rapidfuzz main.py
echo Done. Output: dist\ocr_engine.exe
