

import { Injectable } from '@angular/core';

export interface Finding {
  evidenceId: string;
  ruleId: string;
  category: string;
  severity: 'High' | 'Medium' | 'Low';
  evidence: string;
  context: string;
  sourceStart: number;
  sourceEnd: number;
  explanation: string;
  recommendation: string;
}

interface DetectionRule {
  id: string;
  category: string;
  severity: Finding['severity'];
  pattern: RegExp;
  explanation: string;
  recommendation: string;
}

@Injectable({ providedIn: 'root' })
export class ScannerService {
  private readonly rules: DetectionRule[] = [
    {
      id: 'URG-001',
      category: 'Urgency pressure',
      severity: 'Medium',
      pattern: /\b(?:hurry|act now|limited time|offer ends|ends in \d+|buy now or miss out|buy immediately|last chance|only today|deal expires|countdown timer)\b/gi,
      explanation: 'Time-sensitive language may pressure shoppers into making a quick decision without comparing alternatives.',
      recommendation: 'Check whether the deadline is genuine and whether the offer changes after it expires.'
    },
    {
      id: 'SCA-001',
      category: 'Scarcity pressure',
      severity: 'Medium',
      pattern: /\b(?:only\s+\d+\s+(?:items?\s+)?(?:left\s+in\s+stock|left|remaining|in\s+stock)|limited stock|almost sold out|selling fast|few items left|low stock)\b/gi,
      explanation: 'A scarcity message can create pressure by suggesting that the product may soon become unavailable.',
      recommendation: 'Look for clear stock information and avoid rushing solely because of this message.'
    },
    {
      id: 'SOC-001',
      category: 'Social proof pressure',
      severity: 'Low',
      pattern: /\b(?:\d+\s+people\s+(?:are\s+)?(?:viewing|watching)\s+this|popular choice|trending now|bought by \d+|customers are viewing|people have this in their cart)\b/gi,
      explanation: 'Popularity claims may influence decisions by suggesting that other shoppers are choosing this product.',
      recommendation: 'Check whether the claim has a clear time period or verifiable context.'
    },
    {
      id: 'CHG-001',
      category: 'Hidden or additional charges',
      severity: 'High',
      pattern: /\b(?:convenience fee|handling fee|platform fee|mandatory fee|service charge|additional charges apply|extra charges at checkout)\b/gi,
      explanation: 'Additional charges may increase the final price beyond the amount initially presented.',
      recommendation: 'Review the complete checkout total before placing your order.'
    },
    {
      id: 'SUB-001',
      category: 'Subscription or continuity',
      severity: 'High',
      pattern: /\b(?:auto[- ]?renew(?:s|al)?|automatically renew(?:s|ed)?|renew automatically|subscription\s+(?:automatically\s+)?renew(?:s|al)?|recurring payment|billed every month|free trial then|charged after trial)\b/gi,
      explanation: 'Recurring billing terms may lead to future payments if shoppers do not notice the renewal conditions.',
      recommendation: 'Check the renewal amount, billing frequency and cancellation process.'
    },
    {
      id: 'CHO-001',
      category: 'Potentially manipulative choice',
      severity: 'Medium',
      pattern: /\b(?:no thanks, i (?:prefer|want) to pay more|i don't want to save|continue without (?:discount|savings)|skip savings)\b/gi,
      explanation: 'The wording may frame declining an offer as an unreasonable or undesirable choice.',
      recommendation: 'Compare both choices and make sure declining an offer does not hide another consequence.'
    }
  ];

  private readonly negationPattern =
    /\b(?:no|not|never|without|isn't|aren't|doesn't|don't|cannot|can't|won't|is\s+not|are\s+not|does\s+not|do\s+not|will\s+not)\b(?:\s+\w+){0,5}\s*$/i;

  private getSentence(source: string, index: number): string {
    const start = Math.max(
      source.lastIndexOf('.', index),
      source.lastIndexOf('!', index),
      source.lastIndexOf('?', index),
      source.lastIndexOf(';', index),
      source.lastIndexOf('\n', index)
    ) + 1;

    const endings = [
      source.indexOf('.', index),
      source.indexOf('!', index),
      source.indexOf('?', index),
      source.indexOf(';', index),
      source.indexOf('\n', index)
    ].filter(position => position !== -1);

    const end = endings.length ? Math.min(...endings) : source.length;

    return source.slice(start, end).trim();
  }

  scan(source: string): Finding[] {
    if (!source.trim()) return [];

    const findings: Finding[] = [];
    const seen = new Set<string>();

    for (const rule of this.rules) {
      rule.pattern.lastIndex = 0;

      let match: RegExpExecArray | null;

      while ((match = rule.pattern.exec(source)) !== null) {
        const sourceStart = match.index;
        const sourceEnd = sourceStart + match[0].length;

        const sentenceStart = Math.max(
          source.lastIndexOf('.', sourceStart),
          source.lastIndexOf('!', sourceStart),
          source.lastIndexOf('?', sourceStart),
          source.lastIndexOf(';', sourceStart),
          source.lastIndexOf('\n', sourceStart)
        ) + 1;

        const precedingText = source.slice(sentenceStart, sourceStart);

        if (this.negationPattern.test(precedingText)) {
          continue;
        }

        const context = this.getSentence(source, sourceStart);
        const evidence = match[0];

        const duplicateKey =
          `${rule.id}:${sourceStart}:${sourceEnd}`;

        if (seen.has(duplicateKey)) continue;
        seen.add(duplicateKey);

        findings.push({
          evidenceId: `EV-${rule.id}-${sourceStart}`,
          ruleId: rule.id,
          category: rule.category,
          severity: rule.severity,
          evidence,
          context,
          sourceStart,
          sourceEnd,
          explanation: rule.explanation,
          recommendation: rule.recommendation
        });
      }

      rule.pattern.lastIndex = 0;
    }

    return findings.sort((a, b) => a.sourceStart - b.sourceStart);
  }
}
