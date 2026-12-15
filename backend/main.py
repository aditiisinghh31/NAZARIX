
from fastapi import FastAPI, HTTPException
from fastapi.middleware.cors import CORSMiddleware
from pydantic import BaseModel, Field
from typing import Optional
from datetime import datetime, timezone
import uuid

from database import (
    init_db,
    save_evidence,
    get_all_evidence,
    update_review_status
)

app = FastAPI(
    title="NAZARIX API",
    description="Consumer Dark Pattern Detection and Evidence API",
    version="1.0.0",
)

# Allow the local Next.js frontend to connect
app.add_middleware(
    CORSMiddleware,
    allow_origins=[
        "http://localhost:3000",
        "http://127.0.0.1:3000",
        "https://nazarix-rouge.vercel.app",
    ],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)


class ScanRequest(BaseModel):
    text: str = Field(min_length=1, max_length=20000)
    page_url: Optional[str] = None


class PriceRequest(BaseModel):
    original_price: float = Field(ge=0)
    final_price: float = Field(ge=0)


class ReviewRequest(BaseModel):
    review_status: str


# Five detection categories in the current prototype
DETECTION_RULES = {
    "False Urgency": [
        "only 2 minutes left",
        "ends in",
        "minutes left",
        "only for the next",
        "limited time offer",
        "offer expires today",
        "hurry up",
        "hurry",
        "last chance",
        "don't miss out",
        "before the price goes back",
        "offer may not appear again",
    ],
    "Scarcity Pressure": [
        "only 2 items left",
        "only 2 left",
        "limited stock",
        "low stock",
        "limited quantities",
        "while stocks last",
        "selling fast",
        "almost sold out",
    ],
    "Social Proof Pressure": [
        "thousands of customers are buying",
        "thousands of people are buying",
        "customers are buying right now",
        "people are buying right now",
        "other customers also purchased",
        "customers who viewed this product also purchased",
    ],
    "Basket Sneaking": [
        "added to your basket",
        "automatically added",
        "preselected add-on",
        "added automatically",
    ],
    "Drip Pricing": [
        "additional service fee",
        "processing fee",
        "handling fee",
        "extra charges apply",
        "convenience fee",
    ],
    "Confirm Shaming": [
        "no thanks, i don't want to save",
        "i don't care about saving",
        "no, i prefer paying more",
    ],
    "Subscription Trap": [
        "automatically renews",
        "recurring subscription",
        "auto renewal",
        "continues at full price",
        "renews automatically",
    ],
}

@app.on_event("startup")
def startup_event():
    init_db()


@app.get("/")
def home():
    return {
        "product": "NAZARIX",
        "message": "NAZARIX API is running",
        "version": "1.0.0",
    }


@app.get("/api/health")
def health():
    return {
        "status": "online",
        "database": "connected",
        "detection_engine": "ready",
    }


@app.post("/api/scan")
def scan_page(request: ScanRequest):
    submitted_text = request.text.lower()

    findings = []
    evidence_saved = 0

    for category, keywords in DETECTION_RULES.items():

        matched_indicators = [
            keyword
            for keyword in keywords
            if keyword in submitted_text
        ]

        if not matched_indicators:
            continue

        explanation = (
            f"Potential {category} pattern detected because "
            f"the submitted text contains: "
            f"{', '.join(matched_indicators)}."
        )

        record_id = str(uuid.uuid4())
        created_at = datetime.now(timezone.utc).isoformat()

        finding = {
            "id": record_id,
            "category": category,
            "indicators": matched_indicators,
            "explanation": explanation,
            "confidence": 0.75,
            "confidence_label": "Rule-based match",
            "review_status": "Needs Review",
            "created_at": created_at,
        }
        findings.append(finding)

        evidence_record = {
            "page_url": request.page_url or "Not provided",
            "category": category,
            "indicators": matched_indicators,
            "explanation": explanation,
            "confidence": 0.75,
            "confidence_label": "Rule-based match",
            "review_status": "Needs Review",
            }
        save_evidence(evidence_record)
        evidence_saved += 1


    return {
        "product": "NAZARIX",
        "page_url": request.page_url or "Not provided",
        "scan_status": "completed",
        "findings_count": len(findings),
        "findings": findings,
        "evidence_saved": evidence_saved,
        "disclaimer": (
            "NAZARIX identifies potential dark patterns for "
            "informational purposes. Findings are not legal "
            "verdicts and should be reviewed by a human."
        ),
    }


@app.get("/api/evidence")
def get_evidence():
    records = get_all_evidence()

    return {
        "total_records": len(records),
        "records": records,
    }


@app.patch("/api/evidence/{record_id}/review")
def review_evidence(record_id: str, request: ReviewRequest):

    allowed_statuses = {
        "Needs Review",
        "Reviewed",
        "Dismissed",
    }

    if request.review_status not in allowed_statuses:
        raise HTTPException(
            status_code=400,
            detail=(
                "review_status must be Needs Review, "
                "Reviewed, or Dismissed"
            ),
        )

    updated = update_review_status(
        record_id,
        request.review_status,
    )

    if not updated:
        raise HTTPException(
            status_code=404,
            detail="Evidence record not found",
        )

    return {
        "success": True,
        "id": record_id,
        "review_status": request.review_status,
    }


@app.post("/api/price/analyze")
def analyze_price(request: PriceRequest):

    difference = request.final_price - request.original_price

    if request.original_price > 0:
        percentage_change = (
            difference / request.original_price
        ) * 100
    else:
        percentage_change = 0.0

    return {
        "original_price": request.original_price,
        "final_price": request.final_price,
        "difference": round(difference, 2),
        "percentage_change": round(percentage_change, 2),
        "price_increased": difference > 0,
        "message": (
            "The final price is higher than the original price."
            if difference > 0
            else "No price increase detected."
        ),
    }

