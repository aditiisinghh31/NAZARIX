import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL } from '../../config/api.config';
import { TruePriceSimulatorComponent } from './true-price-simulator.component';

describe('TruePriceSimulatorComponent', () => {
  const baseUrl = 'http://localhost:5239';
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TruePriceSimulatorComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: baseUrl }
      ]
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should validate negative prices and render API price report on valid submission', () => {
    const fixture = TestBed.createComponent(TruePriceSimulatorComponent);
    const comp = fixture.componentInstance;

    comp.form.setValue({ originalPrice: -50, finalPrice: 100 });
    comp.analyze();
    expect(comp.form.invalid).toBe(true);

    comp.form.setValue({ originalPrice: 100, finalPrice: 125 });
    comp.analyze();

    const req = httpMock.expectOne(`${baseUrl}/api/v1/price/analyze`);
    req.flush({
      originalPrice: 100,
      finalPrice: 125,
      difference: 25,
      percentageChange: 25,
      priceIncreased: true,
      message: 'The final price is higher than the original price.'
    });
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('25.00%');
    expect(compiled.textContent).toContain('Checkout Price Increase Detected');
  });
});
