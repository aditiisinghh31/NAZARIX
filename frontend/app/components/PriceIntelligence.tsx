
"use client";

import { useState } from "react";
import { motion } from "framer-motion";
import {
  CircleDollarSign,
  TrendingUp,
  TrendingDown,
  Search,
  LoaderCircle,
  AlertTriangle,
} from "lucide-react";

const API_URL =
  process.env.NEXT_PUBLIC_API_URL || "http://localhost:8000";

type PriceResult = {
  original_price: number;
  final_price: number;
  difference: number;
  percentage_change: number | null;
  price_increased: boolean;
};

export default function PriceIntelligence() {
  const [original, setOriginal] = useState("");
  const [final, setFinal] = useState("");
  const [result, setResult] = useState<PriceResult | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");

  async function analyzePrice() {
    const originalPrice = Number(original);
    const finalPrice = Number(final);

    if (
      original.trim() === "" ||
      final.trim() === "" ||
      !Number.isFinite(originalPrice) ||
      !Number.isFinite(finalPrice) ||
      originalPrice < 0 ||
      finalPrice < 0
    ) {
      setError("Please enter valid non-negative prices.");
      return;
    }

    setLoading(true);
    setError("");
    setResult(null);

    try {
      const response = await fetch(`${API_URL}/api/price/analyze`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
        },
        body: JSON.stringify({
          original_price: originalPrice,
          final_price: finalPrice,
        }),
      });

      const data = await response.json();

      if (!response.ok) {
        throw new Error(
          data.detail
            ? JSON.stringify(data.detail)
            : `Server error: ${response.status}`
        );
      }

      setResult(data);
    } catch (err) {
      setError(
        err instanceof Error ? err.message : "Price analysis failed."
      );
    } finally {
      setLoading(false);
    }
  }

  return (
    <section
      id="price-intelligence"
      className="relative z-10 max-w-6xl mx-auto px-6 md:px-8 py-16"
    >
      <div className="text-center mb-10">
        <CircleDollarSign className="mx-auto text-cyan-300" size={42} />

        <p className="text-cyan-300 text-xs tracking-[0.25em] mt-4">
          PRICE INTELLIGENCE ENGINE
        </p>

        <h2 className="text-3xl md:text-5xl font-semibold mt-3">
          See the real price.
        </h2>

        <p className="text-slate-400 mt-4">
          Compare an advertised price with the final checkout price.
        </p>
      </div>

      <div className="rounded-3xl border border-cyan-300/20 bg-[#0b1425]/90 p-6 md:p-9">
        <div className="grid md:grid-cols-2 gap-6">
          <div>
            <label className="text-sm text-slate-300 block mb-2">
              Original / Advertised Price
            </label>

            <input
              type="number"
              min="0"
              step="0.01"
              value={original}
              onChange={(e) => setOriginal(e.target.value)}
              placeholder="Example: 1000"
              className="w-full bg-[#050914] border border-white/10 rounded-xl p-4 outline-none focus:border-cyan-300/50"
            />
          </div>

          <div>
            <label className="text-sm text-slate-300 block mb-2">
              Final Checkout Price
            </label>

            <input
              type="number"
              min="0"
              step="0.01"
              value={final}
              onChange={(e) => setFinal(e.target.value)}
              placeholder="Example: 1200"
              className="w-full bg-[#050914] border border-white/10 rounded-xl p-4 outline-none focus:border-cyan-300/50"
            />
          </div>
        </div>

        <button
          onClick={analyzePrice}
          disabled={loading}
          className="mt-7 w-full rounded-xl bg-gradient-to-r from-cyan-400 to-blue-500 text-slate-950 font-bold py-4 disabled:opacity-50"
        >
          {loading ? (
            <>
              <LoaderCircle className="inline animate-spin mr-2" size={18} />
              ANALYSING PRICE...
            </>
          ) : (
            <>
              <Search className="inline mr-2" size={18} />
              ANALYSE PRICE
            </>
          )}
        </button>

        {error && (
          <p className="mt-5 text-red-400 text-sm flex gap-2">
            <AlertTriangle size={18} />
            {error}
          </p>
        )}

        {result && (
          <motion.div
            initial={{ opacity: 0, y: 15 }}
            animate={{ opacity: 1, y: 0 }}
            className="mt-8 rounded-2xl border border-white/10 bg-[#050914] p-6"
          >
            <div className="flex items-center gap-3 mb-6">
              {result.price_increased ? (
                <TrendingUp className="text-amber-300" size={28} />
              ) : (
                <TrendingDown className="text-emerald-300" size={28} />
              )}

              <h3 className="text-xl font-semibold">
                Price Analysis Report
              </h3>
            </div>

            <div className="grid grid-cols-2 md:grid-cols-3 gap-4">
              <div>
                <p className="text-xs text-slate-500">Advertised</p>
                <p className="text-2xl font-bold mt-2">
                  {result.original_price.toFixed(2)}
                </p>
              </div>

              <div>
                <p className="text-xs text-slate-500">Final price</p>
                <p className="text-2xl font-bold mt-2">
                  {result.final_price.toFixed(2)}
                </p>
              </div>

              <div>
                <p className="text-xs text-slate-500">Difference</p>
                <p className="text-2xl font-bold mt-2 text-cyan-300">
                  {result.difference > 0 ? "+" : ""}
                  {result.difference.toFixed(2)}
                </p>
              </div>
            </div>

            <div className="mt-7 border-t border-white/10 pt-5">
              <p className="text-sm text-slate-400">
                Percentage change
              </p>

              <p className="text-3xl font-bold text-cyan-300 mt-2">
                {result.percentage_change === null
                  ? "N/A"
                  : `${result.percentage_change.toFixed(2)}%`}
              </p>

              <p className="text-sm text-slate-400 mt-3">
                {result.price_increased
                  ? "The final price is higher than the advertised price."
                  : result.difference < 0
                    ? "The final price is lower than the advertised price."
                    : "The final price matches the advertised price."}
              </p>
            </div>

            <p className="text-xs text-slate-500 mt-6">
              This comparison uses prices entered by the user. It does not
              independently verify a retailer's checkout charges.
            </p>
          </motion.div>
        )}
      </div>
    </section>
  );
}
