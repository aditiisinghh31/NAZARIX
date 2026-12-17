import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL } from '../config/api.config';
import { PriceAnalysisResult, PriceApiService } from './price-api.service';

describe('PriceApiService', () => {
  const baseUrl = 'http://localhost:5239';
  let service: PriceApiService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: baseUrl }
      ]
    });

    service = TestBed.inject(PriceApiService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should analyze prices via POST /api/v1/price/analyze', () => {
    let result: PriceAnalysisResult | undefined;
    service.analyzePrice({ originalPrice: 1000, finalPrice: 1200 }).subscribe(r => (result = r));

    const req = httpMock.expectOne(`${baseUrl}/api/v1/price/analyze`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ originalPrice: 1000, finalPrice: 1200 });
    req.flush({
      originalPrice: 1000,
      finalPrice: 1200,
      difference: 200,
      percentageChange: 20,
      priceIncreased: true,
      message: 'The final price is higher than the original price.'
    });

    expect(result?.difference).toBe(200);
    expect(result?.percentageChange).toBe(20);
  });
});
