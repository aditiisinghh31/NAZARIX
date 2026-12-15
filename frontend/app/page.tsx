
"use client";

import { useEffect, useState } from "react";
import PriceIntelligence from "./components/PriceIntelligence";
import EvidenceVault from "./components/EvidenceVault";
import { motion, AnimatePresence } from "framer-motion";

import {
  ShieldCheck,
  ScanSearch,
  Activity,
  Eye,
  ArrowUpRight,
  Sparkles,
  LockKeyhole,
  CircleDollarSign,
  ChevronRight,
  AlertTriangle,
  CheckCircle2,
  LoaderCircle,
  Globe,
  ScanLine,
  RefreshCw,
  Radar,
} from "lucide-react";

const API_URL =
  process.env.NEXT_PUBLIC_API_URL || "http://localhost:8000";

const features = [
  {
    icon: ScanSearch,
    title: "Dark Pattern Detection",
    description: "Identify potentially manipulative shopping interfaces.",
    status: "LIVE",
  },
  {
    icon: CircleDollarSign,
    title: "Price Intelligence",
    description: "Understand displayed and final prices.",
    status: "LIVE",
  },
  {
    icon: Eye,
    title: "Evidence Intelligence",
    description: "Organise observations, screenshots and explanations.",
    status: "LIVE",
  },
];

type Finding = {
  category?: string;
  indicators?: string[];
  confidence?: string;
  explanation?: string;
};

type ScanResult = {
  findings: Finding[];
  disclaimer: string;
  raw: unknown;
};

export default function Home() {
  const [scanText, setScanText] = useState("");
  const [pageUrl, setPageUrl] = useState("");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  const [result, setResult] = useState<ScanResult | null>(null);

  function scrollToScanner() {
    document.getElementById("scanner")?.scrollIntoView({
      behavior: "smooth",
    });
  }

  async function handleScan() {
    if (!scanText.trim()) {
      setError("Please enter shopping-page text before scanning.");
      return;
    }

    setLoading(true);
    setError("");
    setResult(null);

    try {
      const response = await fetch(`${API_URL}/api/scan`, {
        method: "POST",
        headers: {
          "Content-Type": "application/json",
          Accept: "application/json",
        },
        body: JSON.stringify({
          text: scanText,
          page_url:
            pageUrl.trim() || "https://example.com/product",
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

      const possibleFindings =
        data.findings ??
        data.results ??
        data.detections ??
        data.detected_patterns ??
        data.patterns ??
        data.matches ??
        data.data?.findings ??
        [];

      setResult({
        findings: Array.isArray(possibleFindings)
          ? possibleFindings
          : [],
        disclaimer:
          data.disclaimer ??
          "Automated indicators are not proof of deceptive conduct. Human review and page context are required.",
        raw: data,
      });
    } catch (err) {
      setError(
        err instanceof Error
          ? err.message
          : "Unable to connect to NAZARIX server."
      );
    } finally {
      setLoading(false);
    }
  }

  return (
    <main className="min-h-screen bg-[#050914] text-white overflow-hidden">

      {/* BACKGROUND */}

      <div className="fixed inset-0 pointer-events-none">
        <div className="absolute w-[500px] h-[500px] rounded-full bg-cyan-500/10 blur-[140px] -top-40 -left-40" />
        <div className="absolute w-[500px] h-[500px] rounded-full bg-violet-600/10 blur-[150px] top-40 right-0" />
      </div>

      {/* NAVIGATION */}

      <nav className="relative z-10 flex items-center justify-between px-6 md:px-10 py-6 border-b border-white/10">

        <a href="#" className="flex items-center gap-3">
          <div className="w-10 h-10 rounded-xl bg-cyan-400/10 border border-cyan-300/30 flex items-center justify-center">
            <ShieldCheck className="text-cyan-300" />
          </div>

          <span className="text-2xl font-bold tracking-[0.18em]">
            NAZARIX
          </span>
        </a>

        <div className="hidden md:flex gap-8 text-sm text-slate-400">
          <a href="#" className="text-white">Overview</a>
          <a href="#scanner" className="hover:text-cyan-300 transition">Intelligence</a>
          <a href="#price-intelligence" className="hover:text-cyan-300 transition">Price Intelligence</a>
          <a href="#evidence-vault" className="hover:text-cyan-300 transition">Evidence Vault</a>
          <a href="#about" className="hover:text-cyan-300 transition">About</a>
        </div>

        <div className="rounded-full border border-cyan-300/30 px-4 py-2 text-cyan-200 text-xs md:text-sm">
          Consumer Shield
          <LockKeyhole className="inline ml-2 w-4 h-4" />
        </div>

      </nav>

      {/* HERO */}

      <section className="relative z-10 max-w-7xl mx-auto px-6 md:px-8 pt-20 pb-16 grid lg:grid-cols-2 gap-14 items-center">

        <motion.div
          initial={{ opacity: 0, y: 35 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 0.8 }}
        >

          <div className="inline-flex items-center gap-2 rounded-full border border-cyan-300/20 bg-cyan-300/5 px-4 py-2 text-xs text-cyan-200 mb-8">
            <Sparkles size={14} />
            AI-POWERED CONSUMER INTELLIGENCE
          </div>

          <h1 className="text-5xl md:text-7xl font-semibold leading-[1.1] tracking-tight">
            See beyond.
            <br />
            <span className="text-transparent bg-clip-text bg-gradient-to-r from-cyan-300 to-violet-400">
              Shop smarter.
            </span>
          </h1>

          <p className="text-slate-400 text-lg leading-8 mt-7 max-w-xl">
            Discover hidden charges, identify potentially manipulative
            digital experiences and understand what really happens
            during your online shopping journey.
          </p>

          <div className="flex flex-wrap gap-4 mt-9">

            <button
              onClick={scrollToScanner}
              className="rounded-xl bg-gradient-to-r from-cyan-400 to-blue-500 text-slate-950 font-semibold px-7 py-4 hover:scale-105 transition"
            >
              Explore Intelligence
              <ArrowUpRight className="inline ml-2" size={18} />
            </button>

            <a
              href="#about"
              className="rounded-xl border border-white/15 px-7 py-4 text-slate-200 hover:bg-white/5 transition"
            >
              Discover Platform
            </a>

          </div>

          <div className="flex flex-wrap gap-7 mt-12 text-xs tracking-widest text-slate-500">
            <span>DETECT</span>
            <span>EXPLAIN</span>
            <span>COMPARE</span>
            <span>PROTECT</span>
          </div>

        </motion.div>

        {/* ANIMATED SHIELD */}

        <motion.div
          initial={{ opacity: 0, scale: 0.7 }}
          animate={{ opacity: 1, scale: 1 }}
          transition={{ duration: 1 }}
          className="relative flex justify-center items-center min-h-[420px]"
        >

          <div
            className="absolute w-[330px] h-[330px] rounded-full border border-cyan-300/20 animate-spin"
            style={{ animationDuration: "25s" }}
          />

          <div
            className="absolute w-[270px] h-[270px] rounded-full border border-dashed border-violet-400/30 animate-spin"
            style={{
              animationDuration: "18s",
              animationDirection: "reverse",
            }}
          />

          <motion.div
            animate={{ y: [0, -14, 0] }}
            transition={{
              duration: 4,
              repeat: Infinity,
              ease: "easeInOut",
            }}
            className="relative z-10 w-52 h-52 rounded-full bg-gradient-to-br from-cyan-300/20 via-blue-600/20 to-violet-600/30 border border-cyan-200/30 shadow-[0_0_100px_rgba(34,211,238,0.25)] flex items-center justify-center"
          >
            <ShieldCheck
              size={105}
              strokeWidth={1}
              className="text-cyan-200"
            />
          </motion.div>

          <div className="absolute top-12 right-0 md:right-8 rounded-xl bg-slate-900/90 border border-cyan-300/20 p-4 backdrop-blur-xl">
            <Activity className="text-cyan-300 mb-2" />
            <p className="text-xs text-slate-400">Intelligence Core</p>
            <p className="text-sm text-cyan-200">Online</p>
          </div>

          <div className="absolute bottom-10 left-0 md:left-5 rounded-xl bg-slate-900/90 border border-violet-300/20 p-4 backdrop-blur-xl">
            <Eye className="text-violet-300 mb-2" />
            <p className="text-xs text-slate-400">Consumer Shield</p>
            <p className="text-sm text-violet-200">Active Interface</p>
          </div>

        </motion.div>

      </section>

      {/* SCANNER */}

      <section
        id="scanner"
        className="relative z-10 max-w-6xl mx-auto px-6 md:px-8 py-16 scroll-mt-10"
      >

        <div className="text-center mb-10">
          <div className="inline-flex items-center gap-2 text-cyan-300 text-xs tracking-[0.25em]">
            <Radar size={16} />
            INTELLIGENCE ENGINE
          </div>

          <h2 className="text-3xl md:text-5xl font-semibold mt-4">
            Scan. Discover. Understand.
          </h2>

          <p className="text-slate-400 mt-4">
            Analyse shopping-page text for potentially deceptive design indicators.
          </p>
        </div>

        <div className="rounded-3xl border border-cyan-300/20 bg-[#0b1425]/90 p-6 md:p-9 backdrop-blur-xl">

          <div className="flex items-center gap-3 mb-7">
            <div className="w-11 h-11 rounded-xl bg-cyan-400/10 flex items-center justify-center">
              <ScanLine className="text-cyan-300" />
            </div>

            <div>
              <h3 className="font-semibold">Dark Pattern Scanner</h3>
              <p className="text-xs text-slate-500 mt-1">
                NAZARIX analysis console
              </p>
            </div>
          </div>

          <label className="text-sm text-slate-300 block mb-2">
            Shopping page URL
          </label>

          <div className="flex items-center gap-3 bg-[#050914] border border-white/10 rounded-xl px-4 py-3 mb-6">
            <Globe size={18} className="text-cyan-300" />

            <input
              value={pageUrl}
              onChange={(e) => setPageUrl(e.target.value)}
              placeholder="https://example.com/product"
              className="bg-transparent outline-none w-full text-sm text-white"
            />
          </div>

          <label className="text-sm text-slate-300 block mb-2">
            Shopping page content
          </label>

          <textarea
            value={scanText}
            onChange={(e) => setScanText(e.target.value)}
            placeholder={"Paste shopping-page text here...\n\nHurry up! Limited time offer.\nAdditional service fee applies.\nYour subscription automatically renews."}
            rows={7}
            className="w-full resize-y bg-[#050914] border border-white/10 rounded-xl p-5 text-sm leading-7 outline-none focus:border-cyan-300/50"
          />

          <div className="flex flex-wrap justify-between items-center gap-4 mt-5">

            <p className="text-xs text-slate-500">
              Text-based analysis · Human review recommended
            </p>

            <button
              onClick={handleScan}
              disabled={loading}
              className="flex items-center gap-3 rounded-xl bg-gradient-to-r from-cyan-400 to-blue-500 text-slate-950 font-bold px-8 py-4 disabled:opacity-50"
            >
              {loading ? (
                <>
                  <LoaderCircle className="animate-spin" size={19} />
                  ANALYSING...
                </>
              ) : (
                <>
                  <ScanSearch size={19} />
                  INITIATE SCAN
                </>
              )}
            </button>

          </div>

          {error && (
            <div className="mt-6 p-4 rounded-xl border border-red-400/30 bg-red-400/5 text-red-300 text-sm">
              <AlertTriangle className="inline mr-2" size={20} />
              {error}
            </div>
          )}

        </div>
      </section>

      {/* SCAN RESULTS */}

      <AnimatePresence>
        {result && (
          <motion.section
            id="results"
            initial={{ opacity: 0, y: 30 }}
            animate={{ opacity: 1, y: 0 }}
            exit={{ opacity: 0, y: 20 }}
            className="relative z-10 max-w-6xl mx-auto px-6 md:px-8 py-12"
          >

            <h2 className="text-3xl font-semibold mb-8">
              Intelligence Report
            </h2>

            <div className="grid md:grid-cols-3 gap-5 mb-7">

              <div className="rounded-2xl border border-cyan-300/20 bg-cyan-300/5 p-6">
                <ScanSearch className="text-cyan-300 mb-4" size={27} />
                <p className="text-3xl font-bold">
                  {result.findings.length}
                </p>
                <p className="text-sm text-slate-400 mt-2">
                  Potential indicators
                </p>
              </div>

              <div className="rounded-2xl border border-violet-300/20 bg-violet-300/5 p-6">
                <Activity className="text-violet-300 mb-4" size={27} />
                <p className="text-xl font-bold">
                  {result.findings.length > 0 ? "REVIEW" : "NO MATCH"}
                </p>
                <p className="text-sm text-slate-400 mt-2">
                  Analysis status
                </p>
              </div>

              <div className="rounded-2xl border border-emerald-300/20 bg-emerald-300/5 p-6">
                <ShieldCheck className="text-emerald-300 mb-4" size={27} />
                <p className="text-xl font-bold">COMPLETED</p>
                <p className="text-sm text-slate-400 mt-2">
                  Scanner response received
                </p>
              </div>

            </div>

            {result.findings.length > 0 ? (
              <div className="space-y-4">

                {result.findings.map((finding, index) => (
                  <motion.div
                    key={`${finding.category}-${index}`}
                    initial={{ opacity: 0, x: -15 }}
                    animate={{ opacity: 1, x: 0 }}
                    className="rounded-2xl border border-white/10 bg-white/[0.035] p-6"
                  >

                    <div className="flex flex-wrap justify-between gap-3">
                      <h3 className="font-semibold text-lg">
                        <AlertTriangle className="inline mr-2 text-amber-300" size={20} />
                        {finding.category ?? "Potential pattern"}
                      </h3>

                      <span className="text-xs text-cyan-300 border border-cyan-300/20 rounded-full px-3 py-1">
                        {finding.confidence ?? "REVIEW"}
                      </span>
                    </div>

                    <p className="text-slate-400 text-sm leading-7 mt-4">
                      {finding.explanation ?? "Review the page context."}
                    </p>

                    <div className="flex flex-wrap gap-2 mt-4">
                      {finding.indicators?.map((indicator, i) => (
                        <span
                          key={i}
                          className="rounded-lg bg-amber-300/10 border border-amber-300/20 px-3 py-2 text-xs text-amber-200"
                        >
                          {indicator}
                        </span>
                      ))}
                    </div>

                  </motion.div>
                ))}

              </div>
            ) : (
              <div className="rounded-2xl border border-white/10 p-8 text-center">
                <CheckCircle2 className="text-emerald-300 mx-auto mb-4" size={35} />
                <h3 className="text-xl font-semibold">
                  No matching indicators found
                </h3>
              </div>
            )}

            <div className="mt-7 rounded-xl border border-amber-300/20 bg-amber-300/5 p-5">
              <p className="text-xs text-amber-200 font-semibold mb-2">
                IMPORTANT DISCLAIMER
              </p>
              <p className="text-sm text-slate-400 leading-7">
                {result.disclaimer}
              </p>
            </div>

            <details className="mt-5 rounded-xl border border-white/10 p-5">
              <summary className="text-sm text-cyan-300 cursor-pointer">
                View raw API response
              </summary>
              <pre className="mt-4 overflow-x-auto text-xs text-slate-400 whitespace-pre-wrap">
                {JSON.stringify(result.raw, null, 2)}
              </pre>
            </details>

            <button
              onClick={() => {
                setResult(null);
                setScanText("");
                setError("");
              }}
              className="mt-6 flex items-center gap-2 text-sm text-cyan-300"
            >
              <RefreshCw size={16} />
              Start a new scan
            </button>

          </motion.section>
        )}
      </AnimatePresence>

      {/* PRICE INTELLIGENCE */}

      <section
        id="price-intelligence"
        className="relative z-10 scroll-mt-10"
      >
        <PriceIntelligence />
      </section>

      {/* EVIDENCE VAULT */}

      <section
        id="evidence-vault"
        className="relative z-10 scroll-mt-10 py-12"
      >
        <EvidenceVault />
      </section>

      {/* MODULES */}

      <section
        id="about"
        className="relative z-10 max-w-7xl mx-auto px-6 md:px-8 py-16"
      >

        <div className="flex items-center justify-between mb-8">
          <div>
            <p className="text-cyan-300 text-xs tracking-[0.25em]">
              SYSTEM CAPABILITIES
            </p>

            <h2 className="text-3xl font-semibold mt-3">
              Intelligence Modules
            </h2>
          </div>

          <Activity className="text-cyan-300" />
        </div>

        <div className="grid md:grid-cols-3 gap-5">

          {features.map((feature, index) => {
            const Icon = feature.icon;

            return (
              <motion.div
                key={feature.title}
                initial={{ opacity: 0, y: 25 }}
                whileInView={{ opacity: 1, y: 0 }}
                viewport={{ once: true }}
                transition={{ delay: index * 0.15 }}
                className="rounded-2xl border border-white/10 bg-white/[0.035] p-7"
              >

                <Icon className="text-cyan-300" size={30} />

                <div className="mt-8 flex items-center justify-between gap-2">
                  <h3 className="font-semibold text-lg">
                    {feature.title}
                  </h3>
                  <ChevronRight className="text-slate-500" />
                </div>

                <p className="text-slate-400 text-sm leading-6 mt-3">
                  {feature.description}
                </p>

                <p className="text-[10px] tracking-widest text-cyan-300 mt-7">
                  {feature.status}
                </p>

              </motion.div>
            );
          })}

        </div>
      </section>

      {/* FOOTER */}

      <footer className="relative z-10 border-t border-white/10 px-8 py-7 text-center text-xs text-slate-500">
        NAZARIX © 2026 — SEE BEYOND. SHOP SMARTER.
      </footer>

    </main>
  );
}

