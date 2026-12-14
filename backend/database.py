
import sqlite3
import json
import uuid

from pathlib import Path
from datetime import datetime, timezone

BASE_DIR = Path(__file__).resolve().parent
DB_PATH = BASE_DIR / "nazarix.db"


def get_connection():
    connection = sqlite3.connect(DB_PATH)
    connection.row_factory = sqlite3.Row
    return connection


def init_db():
    connection = get_connection()

    connection.execute("""
        CREATE TABLE IF NOT EXISTS evidence_records (
            id TEXT PRIMARY KEY,
            page_url TEXT,
            category TEXT NOT NULL,
            indicators TEXT,
            explanation TEXT,
            confidence REAL,
            confidence_label TEXT,
            review_status TEXT NOT NULL,
            created_at TEXT NOT NULL,
            details TEXT
        )
    """)

    connection.commit()
    connection.close()


def save_evidence(finding):

    record_id = str(uuid.uuid4())
    created_at = datetime.now(timezone.utc).isoformat()

    connection = get_connection()

    connection.execute("""
        INSERT INTO evidence_records (
            id, page_url, category, indicators,
            explanation, confidence, confidence_label,
            review_status, created_at, details
        )
        VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
    """, (
        record_id,
        finding.get("page_url"),
        finding.get("category", "Unknown"),
        json.dumps(finding.get("indicators", [])),
        finding.get("explanation", ""),
        float(finding.get("confidence", 0)),
        finding.get("confidence_label", "Rule-based match"),
        finding.get("review_status", "Needs Review"),
        created_at,
        json.dumps(finding, default=str)
    ))

    connection.commit()
    connection.close()

    return record_id


def get_all_evidence():

    connection = get_connection()

    rows = connection.execute("""
        SELECT * FROM evidence_records
        ORDER BY created_at DESC
    """).fetchall()

    connection.close()

    records = []

    for row in rows:
        records.append({
            "id": row["id"],
            "page_url": row["page_url"],
            "category": row["category"],
            "indicators": json.loads(row["indicators"] or "[]"),
            "explanation": row["explanation"],
            "confidence": row["confidence"],
            "confidence_label": row["confidence_label"],
            "review_status": row["review_status"],
            "created_at": row["created_at"]
        })

    return records


def update_review_status(record_id, status):

    allowed_statuses = [
        "Needs Review",
        "Reviewed",
        "Dismissed"
    ]

    if status not in allowed_statuses:
        raise ValueError("Invalid review status")

    connection = get_connection()

    cursor = connection.execute("""
        UPDATE evidence_records
        SET review_status = ?
        WHERE id = ?
    """, (status, record_id))

    connection.commit()

    updated = cursor.rowcount > 0

    connection.close()

    return updated
