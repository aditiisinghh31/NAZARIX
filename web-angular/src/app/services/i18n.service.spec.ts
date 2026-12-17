import { TestBed } from '@angular/core/testing';
import { I18nService } from './i18n.service';

describe('I18nService', () => {
  beforeEach(() => {
    globalThis.localStorage?.clear();
    TestBed.configureTestingModule({});
  });

  it('should default to English and toggle cleanly to Hindi and back', () => {
    const service = TestBed.inject(I18nService);
    expect(service.language()).toBe('en');
    expect(service.t('nav.overview')).toBe('Overview');

    service.toggleLanguage();
    expect(service.language()).toBe('hi');
    expect(service.isHindi()).toBe(true);
    expect(service.t('nav.overview')).toBe('अवलोकन');

    service.setLanguage('en');
    expect(service.language()).toBe('en');
  });
});
