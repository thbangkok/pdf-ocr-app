"""
Entry point for the OCR engine subprocess.
Reads a JSON command from stdin, writes a JSON result to stdout.
"""
import json
import sys
from pdf_renderer import get_page_count
from template_matcher import match_template, process_fields
from fingerprint_builder import build_fingerprint


def handle_process(payload: dict) -> dict:
    pdf_path = payload["pdf_path"]
    templates = payload.get("available_templates", [])
    forced_template = payload.get("template")
    detect = payload.get("detect_template", True)

    pages = []
    page_count = get_page_count(pdf_path)

    for page_num in range(page_count):
        if forced_template:
            matched_id = forced_template["id"]
            matched_name = forced_template["name"]
            detection_conf = 1.0
            template = forced_template
        elif detect and templates:
            match = match_template(pdf_path, templates)
            matched_id = match["template_id"]
            detection_conf = match["confidence"]
            template = next((t for t in templates if t["id"] == matched_id), None)
            matched_name = template["name"] if template else None
        else:
            matched_id = None
            matched_name = None
            detection_conf = 0.0
            template = None

        fields = process_fields(pdf_path, template, page_number=page_num) if template else []

        pages.append({
            "page_number": page_num + 1,
            "matched_template_id": matched_id,
            "matched_template_name": matched_name,
            "detection_confidence": detection_conf,
            "fields": fields
        })

    return {"file_path": pdf_path, "pages": pages}


def handle_build_fingerprint(payload: dict) -> dict:
    return build_fingerprint(
        sample_paths=payload["sample_pdf_paths"],
        existing_hashes=payload.get("existing_hashes", [])
    )


HANDLERS = {
    "process": handle_process,
    "build_fingerprint": handle_build_fingerprint,
}


def main():
    raw = sys.stdin.read()
    try:
        request = json.loads(raw)
        command = request["command"]
        payload = request["payload"]

        if command not in HANDLERS:
            raise ValueError(f"Unknown command: {command}")

        result = HANDLERS[command](payload)
        print(json.dumps(result))

    except Exception as e:
        print(json.dumps({"error": str(e), "type": type(e).__name__}), file=sys.stderr)
        sys.exit(1)


if __name__ == "__main__":
    main()
