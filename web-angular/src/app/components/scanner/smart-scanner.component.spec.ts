import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { routes } from '../../app.routes';
import { API_BASE_URL } from '../../config/api.config';
import { SmartScannerComponent } from './smart-scanner.component';

describe('SmartScannerComponent', () => {
  const baseUrl = 'http://localhost:5239';
  let httpMock: HttpTestingController;
  let router: Router;

  beforeEach(async () => {
    globalThis.localStorage?.clear();
    await TestBed.configureTestingModule({
      imports: [SmartScannerComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter(routes),
        { provide: API_BASE_URL, useValue: baseUrl }
      ]
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    httpMock.verify();
    globalThis.localStorage?.clear();
  });

  it('should validate optional pageUrl and scan text using FindingCardComponent', () => {
    const fixture = TestBed.createComponent(SmartScannerComponent);
    const comp = fixture.componentInstance;

    comp.form.setValue({ pageUrl: 'ftp://bad', scanText: 'Hurry!' });
    expect(comp.canScan()).toBe(false);

    comp.form.setValue({
      pageUrl: 'https://example.com/product',
      scanText: 'Hurry! Only 2 items left in stock.'
    });
    comp.scan();
    fixture.detectChanges();

    expect(comp.findings().length).toBe(2);
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelectorAll('app-finding-card').length).toBe(2);
  });

  it('should redirect guests to /login when saving a finding', async () => {
    const fixture = TestBed.createComponent(SmartScannerComponent);
    const comp = fixture.componentInstance;

    comp.form.setValue({ pageUrl: '', scanText: 'Hurry!' });
    comp.scan();
    comp.handleSaveRequested(comp.findings()[0]);
    await fixture.whenStable();

    expect(router.url).toContain('/login');
  });
});
