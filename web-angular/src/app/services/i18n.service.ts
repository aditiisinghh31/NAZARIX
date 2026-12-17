import { Injectable, computed, signal } from '@angular/core';

export type UiLanguage = 'en' | 'hi';

const LANG_STORAGE_KEY = 'nazarix.ui.language';

const TRANSLATIONS: Record<UiLanguage, Record<string, string>> = {
  en: {
    'brand.subtitle': 'CONSUMER INTELLIGENCE',
    'nav.workspace': 'WORKSPACE',
    'nav.overview': 'Overview',
    'nav.scanner': 'Smart Scanner',
    'nav.visualTruth': 'Visual Truth Lens',
    'nav.priceSimulator': 'True Price Simulator',
    'nav.ethicalMirror': 'Ethical Mirror',
    'nav.consumerGuardian': 'Consumer Guardian',
    'nav.evidenceStudio': 'Evidence Studio',
    'nav.adminConsole': 'Admin Console',
    'nav.signIn': 'Sign In',
    'nav.register': 'Register',
    'nav.signOut': 'Sign out',
    'nav.coreTag': 'CORE',
    'sidebar.title': 'Shop with clarity.',
    'sidebar.desc': 'Understand the signals behind every purchase.',
    'topbar.workspace': 'Workspace',
    'topbar.eyebrow': 'CONSUMER PROTECTION INTELLIGENCE',
    'footer.tagline': 'DETECT · EXPLAIN · COMPARE · PROTECT',
    'footer.right': 'BUILDING TRANSPARENT DIGITAL COMMERCE',
    'overview.title': 'See beyond.',
    'overview.subtitle': 'Shop smarter. Make decisions with confidence.',
    'overview.badge': 'NAZARIX PLATFORM · LIVE WORKSPACE',
    'overview.heroEyebrow': 'YOUR SHOPPING, DECODED',
    'overview.heroHeadline1': "Don't just shop.",
    'overview.heroHeadline2': 'Understand.',
    'overview.heroBody':
      'Detect dark patterns, uncover pricing signals and understand what sits behind the checkout button.',
    'overview.heroCta': 'Explore Smart Scanner',
    'overview.sectionTitle': 'Your intelligence workspace',
    'overview.sectionSubtitle': 'Tools designed to make online shopping more transparent.',
    'overview.modulePreview': 'MODULE PREVIEW',
    'overview.explore': 'Explore module',
    'overview.integrityLead': 'Evidence first.',
    'overview.integrityBody':
      'NAZARIX explains potential findings and avoids unsupported accusations.',
    'mod.scanner.title': 'Smart Shopping Scanner',
    'mod.scanner.desc': 'Identify potentially manipulative shopping patterns.',
    'mod.visual.title': 'Visual Truth Lens',
    'mod.visual.desc': 'Examine visual evidence and promotional claims.',
    'mod.price.title': 'True Price Simulator',
    'mod.price.desc': 'Compare prices, hidden fees and what-if ownership scenarios.',
    'mod.mirror.title': 'Ethical Mirror',
    'mod.mirror.desc': 'Assess merchant transparency and calculate a Decision Clarity Score.',
    'mod.guardian.title': 'Consumer Guardian',
    'mod.guardian.desc': 'Track risk alerts, actionable recommendations, and saved finding history.',
    'mod.evidence.title': 'Evidence & Complaint Studio',
    'mod.evidence.desc': 'Organise findings into understandable evidence and PDF reports.',
    'price.title': 'True Price Simulator',
    'price.subtitle': 'Compare advertised prices, hidden fees, and recurring subscription costs.',
    'price.whatIfTitle': 'What-If & Hidden Fee Simulator',
    'price.whatIfSubtitle':
      'Break down shipping, convenience charges, taxes, preselected add-ons, and recurring monthly fees.'
  },
  hi: {
    'brand.subtitle': 'उपभोक्ता बुद्धिमत्ता',
    'nav.workspace': 'कार्यक्षेत्र',
    'nav.overview': 'अवलोकन',
    'nav.scanner': 'स्मार्ट स्कैनर',
    'nav.visualTruth': 'विज़ुअल ट्रुथ लेंस',
    'nav.priceSimulator': 'सही मूल्य सिम्युलेटर',
    'nav.ethicalMirror': 'एथिकल मिरर',
    'nav.consumerGuardian': 'कंज्यूमर गार्जियन',
    'nav.evidenceStudio': 'साक्ष्य एवं शिकायत स्टूडियो',
    'nav.adminConsole': 'एडमिन कंसोल',
    'nav.signIn': 'साइन इन',
    'nav.register': 'पंजीकरण',
    'nav.signOut': 'साइन आउट',
    'nav.coreTag': 'मुख्य',
    'sidebar.title': 'स्पष्टता के साथ खरीदें।',
    'sidebar.desc': 'हर खरीदारी के पीछे छिपे संकेतों को समझें।',
    'topbar.workspace': 'कार्यक्षेत्र',
    'topbar.eyebrow': 'उपभोक्ता संरक्षण बुद्धिमत्ता',
    'footer.tagline': 'पहचानें · समझें · तुलना करें · सुरक्षित रहें',
    'footer.right': 'पारदर्शी डिजिटल कॉमर्स का निर्माण',
    'overview.title': 'सत्य से परे देखें।',
    'overview.subtitle': 'समझदारी से खरीदें। आत्मविश्वास के साथ निर्णय लें।',
    'overview.badge': 'NAZARIX प्लेटफ़ॉर्म · लाइव कार्यक्षेत्र',
    'overview.heroEyebrow': 'आपकी खरीदारी, स्पष्ट रूप में',
    'overview.heroHeadline1': 'सिर्फ़ खरीदें नहीं।',
    'overview.heroHeadline2': 'समझें।',
    'overview.heroBody':
      'डार्क पैटर्न पहचानें, छिपे हुए मूल्य संकेतों को उजागर करें और चेकआउट बटन के पीछे की वास्तविकता जानें।',
    'overview.heroCta': 'स्मार्ट स्कैनर खोलें',
    'overview.sectionTitle': 'आपका इंटेलिजेंस कार्यक्षेत्र',
    'overview.sectionSubtitle': 'ऑनलाइन खरीदारी को अधिक पारदर्शी बनाने के लिए डिज़ाइन किए गए टूल।',
    'overview.modulePreview': 'मॉड्यूल पूर्वावलोकन',
    'overview.explore': 'मॉड्यूल देखें',
    'overview.integrityLead': 'पहले साक्ष्य।',
    'overview.integrityBody':
      'NAZARIX संभावित संकेतों की व्याख्या करता है और बिना प्रमाण के आरोपों से बचता है।',
    'mod.scanner.title': 'स्मार्ट शॉपिंग स्कैनर',
    'mod.scanner.desc': 'संभावित भ्रामक शॉपिंग पैटर्न की पहचान करें।',
    'mod.visual.title': 'विज़ुअल ट्रुथ लेंस',
    'mod.visual.desc': 'विज़ुअल स्क्रीनशॉट साक्ष्य और प्रचार दावों की जाँच करें।',
    'mod.price.title': 'सही मूल्य सिम्युलेटर',
    'mod.price.desc': 'मूल्य, छिपे शुल्क और व्हाट-इफ़ लागत परिदृश्यों की तुलना करें।',
    'mod.mirror.title': 'एथिकल मिरर',
    'mod.mirror.desc': 'विक्रेता की पारदर्शिता आँकें और निर्णय स्पष्टता स्कोर निकालें।',
    'mod.guardian.title': 'कंज्यूमर गार्जियन',
    'mod.guardian.desc': 'जोखिम अलर्ट, सुझाव और सहेजे गए साक्ष्य इतिहास देखें।',
    'mod.evidence.title': 'साक्ष्य एवं शिकायत स्टूडियो',
    'mod.evidence.desc': 'साक्ष्यों को व्यवस्थित करें और अंग्रेजी/हिन्दी PDF रिपोर्ट बनाएँ।',
    'price.title': 'सही मूल्य सिम्युलेटर',
    'price.subtitle': 'विज्ञापित मूल्य, छिपे शुल्क और आवर्ती सब्सक्रिप्शन लागत की तुलना करें।',
    'price.whatIfTitle': 'व्हाट-इफ़ और छिपे शुल्क सिम्युलेटर',
    'price.whatIfSubtitle':
      'शिपिंग, सुविधा शुल्क, कर, वैकल्पिक ऐड-ऑन और मासिक सदस्यता शुल्क का विश्लेषण करें।'
  }
};

@Injectable({ providedIn: 'root' })
export class I18nService {
  private readonly langSignal = signal<UiLanguage>(this.readInitialLanguage());

  readonly language = this.langSignal.asReadonly();
  readonly isHindi = computed(() => this.langSignal() === 'hi');

  setLanguage(lang: UiLanguage): void {
    this.langSignal.set(lang);
    try {
      globalThis.localStorage?.setItem(LANG_STORAGE_KEY, lang);
    } catch {
      // Ignore storage errors in restricted environments.
    }
    if (typeof document !== 'undefined') {
      document.documentElement.lang = lang;
    }
  }

  toggleLanguage(): void {
    this.setLanguage(this.langSignal() === 'en' ? 'hi' : 'en');
  }

  t(key: string): string {
    const lang = this.langSignal();
    return TRANSLATIONS[lang][key] ?? TRANSLATIONS.en[key] ?? key;
  }

  private readInitialLanguage(): UiLanguage {
    try {
      const saved = globalThis.localStorage?.getItem(LANG_STORAGE_KEY);
      if (saved === 'hi' || saved === 'en') {
        return saved;
      }
    } catch {
      // Ignore storage read errors.
    }
    return 'en';
  }
}
