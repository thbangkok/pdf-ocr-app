import re
import numpy as np
from rapidfuzz import fuzz
from ocr_engine import ocr_zone, ocr_full_page
from pdf_renderer import render_page


def _signature_score(image: np.ndarray, signature: dict) -> float:
    """Match signature text in a zone. Returns confidence 0–1."""
    result = ocr_zone(image, signature["zone"])
    if not result["text"]:
        return 0.0
    ratio = fuzz.partial_ratio(signature["text"].upper(), result["text"].upper()) / 100.0
    return ratio * result["confidence"]


def _layout_score(image: np.ndarray, fingerprint: dict) -> float:
    """Compare page text blocks against stored layout anchors."""
    page_blocks = ocr_full_page(image)
    if not page_blocks or not fingerprint.get("anchors"):
        return 0.0

    anchor_scores = []
    for anchor in fingerprint["anchors"]:
        zone = anchor["zone"]
        best = 0.0
        for block in page_blocks:
            bz = block["zone"]
            # spatial overlap (IoU-like)
            x_overlap = max(0, min(zone["x"] + zone["w"], bz["x"] + bz["w"]) - max(zone["x"], bz["x"]))
            y_overlap = max(0, min(zone["y"] + zone["h"], bz["y"] + bz["h"]) - max(zone["y"], bz["y"]))
            intersection = x_overlap * y_overlap
            union = zone["w"] * zone["h"] + bz["w"] * bz["h"] - intersection
            iou = intersection / union if union > 0 else 0.0

            # text pattern match (optional)
            pattern_score = 1.0
            if anchor.get("pattern") and block["text"]:
                pattern_score = 0.5 + 0.5 * min(1.0, fuzz.partial_ratio(anchor["pattern"], block["text"]) / 100.0)

            score = iou * pattern_score * block["confidence"]
            best = max(best, score)
        anchor_scores.append(best)

    return float(np.mean(anchor_scores)) if anchor_scores else 0.0


def match_template(pdf_path: str, templates: list[dict]) -> dict:
    """
    Find the best matching template for a PDF page.
    Returns {"template_id": str|None, "confidence": float}.
    """
    if not templates:
        return {"template_id": None, "confidence": 0.0}

    image = render_page(pdf_path, page_number=0)
    best_id = None
    best_score = 0.0

    for tmpl in templates:
        detection = tmpl.get("detection", {})
        method = detection.get("method", "signature")
        score = 0.0

        if method == "signature" and detection.get("signature"):
            score = _signature_score(image, detection["signature"])

        elif method == "layout" and detection.get("layout_fingerprint"):
            score = _layout_score(image, detection["layout_fingerprint"])

        elif method == "both":
            sig_score = 0.0
            lay_score = 0.0
            if detection.get("signature"):
                sig_score = _signature_score(image, detection["signature"])
            if detection.get("layout_fingerprint"):
                lay_score = _layout_score(image, detection["layout_fingerprint"])
            # signature gates the match; layout refines it
            score = sig_score * 0.6 + lay_score * 0.4 if sig_score > 0.3 else sig_score * 0.3

        min_conf = detection.get("signature", {}).get("min_confidence", 0.5) if detection.get("signature") else 0.5
        if score > best_score and score >= min_conf:
            best_score = score
            best_id = tmpl["id"]

    return {"template_id": best_id, "confidence": round(best_score, 4)}


def process_fields(pdf_path: str, template: dict, page_number: int = 0) -> list[dict]:
    """OCR all fields defined in template. Returns list of field results."""
    image = render_page(pdf_path, page_number=page_number)
    results = []

    for field in template.get("fields", []):
        ocr_result = ocr_zone(image, field["zone"])
        text = ocr_result["text"]
        passed = True

        if field.get("validation_regex") and text:
            passed = bool(re.fullmatch(field["validation_regex"], text.strip()))

        results.append({
            "field_name": field["name"],
            "value": text or None,
            "confidence": round(ocr_result["confidence"], 4),
            "passed_validation": passed
        })

    return results
