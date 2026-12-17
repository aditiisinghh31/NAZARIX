import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { vi } from 'vitest';
import { API_BASE_URL } from '../../config/api.config';
import { VisualTruthLensComponent } from './visual-truth-lens.component';

describe('VisualTruthLensComponent', () => {
  const baseUrl = 'http://localhost:5239';
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    globalThis.localStorage?.clear();
    await TestBed.configureTestingModule({
      imports: [VisualTruthLensComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: API_BASE_URL, useValue: baseUrl }
      ]
    }).compileComponents();

    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    vi.restoreAllMocks();
    httpMock.verify();
  });

  it('should reject invalid file types before calling the API', () => {
    const fixture = TestBed.createComponent(VisualTruthLensComponent);
    const comp = fixture.componentInstance;

    const textFile = new File(['hello'], 'notes.txt', { type: 'text/plain' });
    comp.onFileSelected({
      target: { files: [textFile] }
    } as unknown as Event);

    expect(comp.selectedFile()).toBeNull();
    expect(comp.fileValidationError()).toContain('Unsupported file type');
  });

  it('should upload valid PNG and render metadata, findings, and unavailable capabilities', () => {
    vi.spyOn(URL, 'createObjectURL').mockReturnValue('blob:http://localhost/mock-preview');
    vi.spyOn(URL, 'revokeObjectURL').mockImplementation(() => {});

    const fixture = TestBed.createComponent(VisualTruthLensComponent);
    const comp = fixture.componentInstance;

    const pngFile = new File([new Uint8Array([0x89, 0x50, 0x4e, 0x47])], 'promo.png', {
      type: 'image/png'
    });
    comp.onFileSelected({
      target: { files: [pngFile] }
    } as unknown as Event);
    comp.form.patchValue({
      pageUrl: 'https://shop.example.com/offer',
      promotionalText: 'Only 2 items left!'
    });
    comp.analyze();

    const req = httpMock.expectOne(`${baseUrl}/api/v1/visual-truth/analyze`);
    expect(req.request.method).toBe('POST');
    expect(req.request.body instanceof FormData).toBe(true);
    req.flush({
      validated: true,
      image: {
        fileName: 'promo.png',
        detectedFormat: 'PNG',
        contentType: 'image/png',
        fileSizeBytes: 1024,
        sha256: 'abcdef1234567890abcdef1234567890abcdef1234567890abcdef1234567890',
        width: 800,
        height: 450,
        hasEmbeddedMetadata: false,
        resolutionAssessment: 'Captured dimensions: 800x450 px'
      },
      findings: [
        {
          evidenceId: 'VTL-001',
          ruleId: 'SCA-001',
          category: 'Scarcity pressure',
          severity: 'Medium',
          evidence: 'Only 2 items left',
          context: 'Only 2 items left!',
          sourceStart: 0,
          sourceEnd: 17,
          explanation: 'Low stock pressure.',
          recommendation: 'Verify stock independently.'
        }
      ],
      workflowNotes: ['Validated PNG binary signature.'],
      capabilities: [
        {
          capability: 'Automated OCR & vision AI pixel forensics',
          available: false,
          detail: 'Not available on this host.'
        }
      ],
      disclaimer: 'Automated OCR and vision AI pixel forensics are not enabled.'
    });
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('800 × 450');
    expect(text).toContain('Scarcity pressure');
    expect(text).toContain('Unavailable');
  });
});
