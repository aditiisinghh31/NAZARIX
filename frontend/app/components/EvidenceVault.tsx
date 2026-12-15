

"use client";

import { useEffect, useState } from "react";

const API_URL =
  process.env.NEXT_PUBLIC_API_URL || "http://localhost:8000";

type EvidenceRecord = {
  id: string;
  page_url?: string;
  category: string;
  indicators: string[];
  explanation: string;
  confidence: string | number;
  review_status: string;
  created_at: string;
};

type EvidenceResponse = {
  total_records: number;
  records: EvidenceRecord[];
};

export default function EvidenceVault() {
  const [records, setRecords] = useState<EvidenceRecord[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  async function fetchEvidence() {
    setLoading(true);
    setError("");

    try {
      const response = await fetch(`${API_URL}/api/evidence`);

      if (!response.ok) {
        throw new Error("Could not load evidence records.");
      }

      const data: EvidenceResponse = await response.json();
      setRecords(data.records || []);
    } catch (err) {
      setError(
        err instanceof Error
          ? err.message
          : "Something went wrong."
      );
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    fetchEvidence();
  }, []);

  function formatConfidence(value: string | number) {
    if (typeof value === "number") {
      return `${Math.round(
        value <= 1 ? value * 100 : value
      )}%`;
    }

    return value === "rule_match" ? "Rule Match" : value;
  }

  return (
    <section className="mt-10 rounded-2xl border border-cyan-500/20 bg-slate-950/80 p-6 text-white">

      <div className="mb-6 flex flex-wrap items-center justify-between gap-3">
        <div>
          <p className="text-sm font-medium uppercase tracking-widest text-cyan-400">
            NAZARIX Intelligence
          </p>

          <h2 className="mt-1 text-2xl font-bold">
            Evidence Vault
          </h2>

          <p className="mt-1 text-sm text-slate-400">
            Records collected from your scans.
          </p>
        </div>

        <div className="rounded-xl border border-cyan-500/20 bg-cyan-500/10 px-4 py-3">
          <p className="text-xs text-slate-400">
            Total Records
          </p>

          <p className="text-2xl font-bold text-cyan-400">
            {records.length}
          </p>
        </div>
      </div>

      <button
        onClick={fetchEvidence}
        disabled={loading}
        className="mb-5 rounded-lg border border-cyan-400/30 px-4 py-2 text-sm text-cyan-300 hover:bg-cyan-400/10 disabled:opacity-50"
      >
        {loading ? "Loading..." : "Refresh Records"}
      </button>

      {loading && (
        <p className="text-sm text-slate-400">
          Loading evidence...
        </p>
      )}

      {error && (
        <div className="rounded-lg border border-red-500/30 bg-red-500/10 p-4 text-sm text-red-300">
          {error}
          <button
            onClick={fetchEvidence}
            className="ml-3 underline"
          >
            Retry
          </button>
        </div>
      )}

      {!loading && !error && records.length === 0 && (
        <div className="rounded-xl border border-dashed border-slate-700 p-8 text-center">
          <p className="font-medium text-slate-300">
            No evidence yet
          </p>

          <p className="mt-2 text-sm text-slate-500">
            Run a scan to add your first evidence record.
          </p>
        </div>
      )}

      {!loading && !error && (
        <div className="space-y-4">
          {records.map((record) => (
            <article
              key={record.id}
              className="rounded-xl border border-slate-800 bg-slate-900/80 p-5"
            >
              <div className="flex flex-wrap items-start justify-between gap-3">
                <div>
                  <h3 className="font-semibold text-cyan-300">
                    {record.category}
                  </h3>

                  <p className="mt-1 break-all text-xs text-slate-500">
                    {record.page_url || "URL not available"}
                  </p>
                </div>

                <span className="rounded-full border border-amber-500/30 bg-amber-500/10 px-3 py-1 text-xs text-amber-300">
                  {record.review_status}
                </span>
              </div>

              <p className="mt-4 text-sm leading-6 text-slate-300">
                {record.explanation}
              </p>

              <div className="mt-4">
                <p className="mb-2 text-xs font-semibold uppercase tracking-wider text-slate-500">
                  Detection Indicators
                </p>

                <div className="flex flex-wrap gap-2">
                  {(record.indicators || []).map(
                    (indicator, index) => (
                      <span
                        key={`${record.id}-${index}`}
                        className="rounded-lg bg-slate-800 px-3 py-1 text-xs text-slate-300"
                      >
                        {indicator}
                      </span>
                    )
                  )}
                </div>
              </div>

              <div className="mt-4 flex flex-wrap justify-between gap-2 border-t border-slate-800 pt-3 text-xs text-slate-500">
                <span>
                  Confidence: {Math.round(Number(record.confidence) * 100)}%
                </span>

                <span>
                  {record.created_at
                    ? new Date(record.created_at).toLocaleString()
                    : "Date unavailable"}
                </span>
              </div>
            </article>
          ))}
        </div>
      )}
    </section>
  );
}
