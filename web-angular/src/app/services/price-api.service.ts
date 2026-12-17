import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_URL } from '../config/api.config';

export interface PriceAnalysisPayload {
  originalPrice: number;
  finalPrice: number;
}

export interface PriceAnalysisResult {
  originalPrice: number;
  finalPrice: number;
  difference: number;
  percentageChange: number;
  priceIncreased: boolean;
  message: string;
}

export interface WhatIfSimulationPayload {
  advertisedPrice: number;
  shippingFee: number;
  convenienceOrHandlingFee: number;
  taxAmount: number;
  optionalAddOnsTotal: number;
  monthlySubscriptionFee: number;
  subscriptionMonths: number;
  removeOptionalAddOns: boolean;
  avoidRecurringRenewal: boolean;
}

export interface WhatIfSimulationResult {
  advertisedPrice: number;
  immediateCheckoutTotal: number;
  hiddenAndOptionalFeesTotal: number;
  hiddenFeePercentageOfAdvertised: number;
  projectedTotalWithSubscription: number;
  whatIfAdjustedTotal: number;
  potentialSavings: number;
  breakdownNotes: string[];
}

@Injectable({ providedIn: 'root' })
export class PriceApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  analyzePrice(payload: PriceAnalysisPayload): Observable<PriceAnalysisResult> {
    return this.http.post<PriceAnalysisResult>(
      `${this.baseUrl}/api/v1/price/analyze`,
      payload
    );
  }

  simulateWhatIf(payload: WhatIfSimulationPayload): Observable<WhatIfSimulationResult> {
    return this.http.post<WhatIfSimulationResult>(
      `${this.baseUrl}/api/v1/price/simulate`,
      payload
    );
  }
}
