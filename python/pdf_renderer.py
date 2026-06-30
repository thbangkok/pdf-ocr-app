import fitz  # PyMuPDF
import numpy as np


def render_page(pdf_path: str, page_number: int = 0, dpi: int = 300) -> np.ndarray:
    """Render a PDF page to a numpy image array."""
    doc = fitz.open(pdf_path)
    page = doc[page_number]
    mat = fitz.Matrix(dpi / 72, dpi / 72)
    pix = page.get_pixmap(matrix=mat, colorspace=fitz.csRGB)
    img = np.frombuffer(pix.samples, dtype=np.uint8).reshape(pix.height, pix.width, 3)
    doc.close()
    return img


def get_page_count(pdf_path: str) -> int:
    doc = fitz.open(pdf_path)
    count = doc.page_count
    doc.close()
    return count


def page_size(pdf_path: str, page_number: int = 0) -> tuple[float, float]:
    """Return (width, height) in points."""
    doc = fitz.open(pdf_path)
    rect = doc[page_number].rect
    doc.close()
    return rect.width, rect.height
