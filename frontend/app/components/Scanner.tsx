
"use client";

import { useState } from "react";
import { ScanSearch, Loader2, ShieldCheck } from "lucide-react";

export default function Scanner() {
  const [text, setText] = useState("");
  const [url, setUrl] = useState("");
  const [result, setResult] = useState<any>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");

  async function handleScan() {
    if (!text.trim()) {
      setError("Please enter shopping page text.");
      return;
    }

    setLoading(true);
    setError("");
    setResult(null);

    try {
        const API_URL =
        process.env.NEXT_PUBLIC_API_URL || "http://localhost:8000";
      const response = await fetch(`${API_URL}/api/scan`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          Accept: "application/json",
        },
        body: JSON.stringify({
          text: text,
          page_url: url || "https://example.com/product",
        }),
      });

      const data = await response.json();

      if (!response.ok) {
        throw new Error(JSON.stringify(data.detail || data));
      }

      setResult(data);
    } catch (err) {
      setError(
        err instanceof Error ? err.message : "Something went wrong."
      );
    } finally {
      setLoading(false);
    }
  }

  return (
    <section className="relative z-10 max-w-5xl mx-auto px-8 py-16">
      <div className="text-center mb-10">
        <ScanSearch className="mx-auto text-cyan-300" size={42} />
        <h2 className="text-3xl font-bold mt-4">
          NAZARIX Intelligence Scanner
        </h2>
        <p className="text-slate-400 mt-3">
          Analyse shopping experiences for potential dark patterns.
        </p>
      </div>

      <div className="rounded-2xl border border-cyan-300/20 bg-slate-900/70 p-7">
        <label className="block text-sm text-slate-300 mb-2">
          Shopping page URL
        </label>

        <input
          value={url}
          onChange={(e) => setUrl(e.target.value)}
          placeholder="https://example.com/product"
          className="w-full rounded-xl bg-slate-950 border border-white/10 p-4 text-white mb-6"
        />

        <label className="block text-sm text-slate-300 mb-2">
          Shopping page text
        </label>

        <textarea
          value={text}
          onChange={(e) => setText(e.target.value)}
          placeholder="Paste shopping page text here..."
          rows={6}
          className="w-full rounded-xl bg-slate-950 border border-white/10 p-4 text-white resize-y"
        />

        <button
          onClick={handleScan}
          disabled={loading}
          className="mt-6 w-full rounded-xl bg-gradient-to-r from-cyan-400 to-blue-500 text-slate-950 font-bold py-4 disabled:opacity-50"
        >
          {loading ? (
            <>
              <Loader2 className="inline animate-spin mr-2" size={18} />
              Analysing...
            </>
          ) : (
            <>
              <ScanSearch className="inline mr-2" size={18} />
              INITIATE SCAN
            </>
          )}
        </button>

        {error && (
          <p className="mt-5 text-red-400 text-sm">{error}</p>
        )}

        {result && (
          <div className="mt-8 rounded-xl border border-cyan-300/20 bg-slate-950 p-5">
            <div className="flex items-center gap-2 mb-4">
              <ShieldCheck className="text-cyan-300" />
              <h3 className="text-xl font-semibold">
                Scan Results
              </h3>
            </div>

            <pre className="text-sm text-cyan-100 whitespace-pre-wrap break-words overflow-x-auto">
              {JSON.stringify(result, null, 2)}
            </pre>

            <p className="text-xs text-slate-400 mt-5">
              Automated indicators are not proof of deceptive conduct.
              Review the surrounding page context.
            </p>
          </div>
        )}
      </div>
    </section>
  );
}
