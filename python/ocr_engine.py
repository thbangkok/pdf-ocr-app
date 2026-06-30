import easyocr
import numpy as np

_reader: easyocr.Reader | None = None


def _get_reader() -> easyocr.Reader:
    global _reader
    if _reader is None:
        _reader = easyocr.Reader(["en"], gpu=False, verbose=False)
    return _reader


def ocr_zone(image: np.ndarray, zone: dict) -> dict:
    """
    OCR a relative zone {x, y, w, h} (0.0–1.0) from image.
    Returns {"text": str, "confidence": float}.
    """
    h, w = image.shape[:2]
    x1 = int(zone["x"] * w)
    y1 = int(zone["y"] * h)
    x2 = int((zone["x"] + zone["w"]) * w)
    y2 = int((zone["y"] + zone["h"]) * h)

    crop = image[y1:y2, x1:x2]
    if crop.size == 0:
        return {"text": "", "confidence": 0.0}

    results = _get_reader().readtext(crop, detail=1)
    if not results:
        return {"text": "", "confidence": 0.0}

    texts = [r[1] for r in results]
    confidences = [r[2] for r in results]
    return {
        "text": " ".join(texts).strip(),
        "confidence": float(np.mean(confidences))
    }


def ocr_full_page(image: np.ndarray) -> list[dict]:
    """
    OCR entire page. Returns list of {text, confidence, bbox}.
    bbox is in relative coordinates.
    """
    h, w = image.shape[:2]
    results = _get_reader().readtext(image, detail=1)
    output = []
    for bbox, text, conf in results:
        xs = [p[0] for p in bbox]
        ys = [p[1] for p in bbox]
        output.append({
            "text": text,
            "confidence": float(conf),
            "zone": {
                "x": min(xs) / w,
                "y": min(ys) / h,
                "w": (max(xs) - min(xs)) / w,
                "h": (max(ys) - min(ys)) / h,
            }
        })
    return output
