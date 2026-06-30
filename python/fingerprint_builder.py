import hashlib
import numpy as np
from ocr_engine import ocr_full_page
from pdf_renderer import render_page

SIMILARITY_THRESHOLD = 0.80
MIN_SAMPLES = 3


def _file_hash(path: str) -> str:
    with open(path, "rb") as f:
        return hashlib.sha256(f.read()).hexdigest()[:16]


def _extract_block_positions(pdf_path: str) -> list[dict]:
    """Extract normalized text block positions from first page."""
    image = render_page(pdf_path, page_number=0)
    blocks = ocr_full_page(image)
    # keep only position center + approximate size as structural fingerprint
    return [
        {
            "cx": b["zone"]["x"] + b["zone"]["w"] / 2,
            "cy": b["zone"]["y"] + b["zone"]["h"] / 2,
            "w": b["zone"]["w"],
            "h": b["zone"]["h"],
            "text": b["text"],
        }
        for b in blocks
    ]


def _structural_similarity(blocks_a: list[dict], blocks_b: list[dict]) -> float:
    """Compute layout similarity score between two pages (0–1)."""
    if not blocks_a or not blocks_b:
        return 0.0

    centers_a = np.array([[b["cx"], b["cy"]] for b in blocks_a])
    centers_b = np.array([[b["cx"], b["cy"]] for b in blocks_b])

    matched = 0
    for ca in centers_a:
        dists = np.linalg.norm(centers_b - ca, axis=1)
        if dists.min() < 0.05:  # within 5% of page dimension
            matched += 1

    return matched / max(len(centers_a), len(centers_b))


def _build_anchors(all_blocks: list[list[dict]]) -> list[dict]:
    """Find text block positions that appear consistently across all samples."""
    if not all_blocks:
        return []

    reference = all_blocks[0]
    anchors = []

    for ref_block in reference:
        present_in_all = True
        for other_blocks in all_blocks[1:]:
            centers = np.array([[b["cx"], b["cy"]] for b in other_blocks])
            ref_center = np.array([ref_block["cx"], ref_block["cy"]])
            if len(centers) == 0 or np.linalg.norm(centers - ref_center, axis=1).min() >= 0.05:
                present_in_all = False
                break

        if present_in_all:
            anchors.append({
                "zone": {
                    "x": ref_block["cx"] - ref_block["w"] / 2,
                    "y": ref_block["cy"] - ref_block["h"] / 2,
                    "w": ref_block["w"],
                    "h": ref_block["h"],
                },
                "pattern": ref_block["text"] if len(ref_block["text"]) < 30 else None
            })

    return anchors


def build_fingerprint(sample_paths: list[str], existing_hashes: list[str] | None = None) -> dict:
    """
    Build a layout fingerprint from sample PDFs.
    Returns fingerprint dict + metadata.
    """
    existing_hashes = existing_hashes or []
    all_hashes = list(existing_hashes)
    all_blocks = []

    for path in sample_paths:
        h = _file_hash(path)
        if h in all_hashes:
            continue
        all_hashes.append(h)
        all_blocks.append(_extract_block_positions(path))

    if len(all_blocks) < MIN_SAMPLES:
        return {
            "sufficient_for_template": False,
            "avg_similarity": 0.0,
            "fingerprint": None,
            "message": f"Need at least {MIN_SAMPLES} unique samples (got {len(all_blocks)})"
        }

    # compute pairwise similarity
    scores = []
    for i in range(len(all_blocks)):
        for j in range(i + 1, len(all_blocks)):
            scores.append(_structural_similarity(all_blocks[i], all_blocks[j]))

    avg_sim = float(np.mean(scores)) if scores else 0.0
    sufficient = avg_sim >= SIMILARITY_THRESHOLD

    fingerprint = None
    if sufficient:
        anchors = _build_anchors(all_blocks)
        fingerprint = {
            "sample_count": len(all_hashes),
            "avg_similarity": round(avg_sim, 4),
            "anchors": anchors,
            "sample_hashes": all_hashes
        }

    return {
        "sufficient_for_template": sufficient,
        "avg_similarity": round(avg_sim, 4),
        "fingerprint": fingerprint,
        "message": (
            f"Similarity {avg_sim:.0%} — suitable for layout matching"
            if sufficient
            else f"Similarity {avg_sim:.0%} is below {SIMILARITY_THRESHOLD:.0%} threshold. Add more consistent samples."
        )
    }
