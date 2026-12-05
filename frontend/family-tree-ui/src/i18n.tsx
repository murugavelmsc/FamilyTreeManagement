import { createContext, useContext, type ReactNode } from 'react';

export type LanguageCode = 'en' | 'ta' | 'hi';
type TranslationMap = Record<string, string>;

const translations: Record<LanguageCode, TranslationMap> = {
  en: {},
  ta: {
    'Family Tree Management': 'குடும்ப மர நிர்வாகம்',
    'Sign in': 'உள்நுழை',
    'Language': 'மொழி',
    'YOUR FAMILY': 'உங்கள் குடும்பம்',
    'MEMORIES & PLACES': 'நினைவுகள் மற்றும் இடங்கள்',
    'TOOLS': 'கருவிகள்',
    'Overview': 'கண்ணோட்டம்',
    'Family tree': 'குடும்ப மரம்',
    'Families': 'குடும்பங்கள்',
    'Members': 'உறுப்பினர்கள்',
    'Relationships': 'உறவுகள்',
    'Marriages': 'திருமணங்கள்',
    'Generations': 'தலைமுறைகள்',
    'Timeline': 'காலவரிசை',
    'Calendar': 'நாட்காட்டி',
    'Locations': 'இடங்கள்',
    'Family map': 'குடும்ப வரைபடம்',
    'Photos & media': 'புகைப்படங்கள் மற்றும் ஊடகங்கள்',
    'Documents': 'ஆவணங்கள்',
    'Reports': 'அறிக்கைகள்',
    'Search': 'தேடல்',
    'Family sharing': 'குடும்பப் பகிர்வு',
    'Import & export': 'இறக்குமதி மற்றும் ஏற்றுமதி',
    'Notifications': 'அறிவிப்புகள்',
    'Account settings': 'கணக்கு அமைப்புகள்',
    'Administration': 'நிர்வாகம்',
    'Search your archive': 'உங்கள் ஆவணத்தைத் தேடுங்கள்',
    'Search family archive': 'குடும்ப ஆவணத்தைத் தேடுங்கள்',
    'Sign out': 'வெளியேறு',
    'Your account': 'உங்கள் கணக்கு',
    'MADE FOR FAMILIES': 'குடும்பங்களுக்காக உருவாக்கப்பட்டது',
    'Keep the stories that bring you together.': 'உங்களை இணைக்கும் கதைகளைப் பாதுகாக்கவும்.',
    'Preparing your family archive…': 'உங்கள் குடும்ப ஆவணம் தயாராகிறது…',
    'Restoring your session': 'உங்கள் அமர்வு மீட்டமைக்கப்படுகிறது',
    'Loading page': 'பக்கம் ஏற்றப்படுகிறது',
    'Account help': 'கணக்கு உதவி',
    'Email instructions': 'மின்னஞ்சல் வழிமுறைகள்',
    'Account email': 'கணக்கு மின்னஞ்சல்',
    'Send password reset': 'கடவுச்சொல் மீட்டமைப்பு அனுப்பு',
    'Resend verification': 'சரிபார்ப்பை மீண்டும் அனுப்பு',
    'Use a one-time token': 'ஒருமுறை பயன்படுத்தும் குறியீட்டைப் பயன்படுத்தவும்',
    'Verification or password-reset token': 'சரிபார்ப்பு அல்லது கடவுச்சொல் மீட்டமைப்பு குறியீடு',
    'Verify email': 'மின்னஞ்சலைச் சரிபார்',
    'New password (at least 12 characters)': 'புதிய கடவுச்சொல் (குறைந்தது 12 எழுத்துகள்)',
    'Reset password': 'கடவுச்சொல்லை மீட்டமை',
    'Change signed-in password': 'உள்நுழைந்த கணக்கின் கடவுச்சொல்லை மாற்று',
    'Current password': 'தற்போதைய கடவுச்சொல்',
    'Change password': 'கடவுச்சொல்லை மாற்று',
    'Welcome back. Sign in to continue to your family archive.': 'மீண்டும் வரவேற்கிறோம். குடும்ப ஆவணத்தைத் தொடர உள்நுழையுங்கள்.',
    'Email address': 'மின்னஞ்சல் முகவரி',
    'Password': 'கடவுச்சொல்',
    'Sign in securely': 'பாதுகாப்பாக உள்நுழை',
    'Forgot password or need to verify your email?': 'கடவுச்சொல் மறந்துவிட்டதா அல்லது மின்னஞ்சலைச் சரிபார்க்க வேண்டுமா?',
    'Enter both email and password.': 'மின்னஞ்சல் மற்றும் கடவுச்சொல் இரண்டையும் உள்ளிடவும்.',
    'Login failed. Verify credentials and API availability.': 'உள்நுழைவு தோல்வியடைந்தது. விவரங்களையும் சேவை இணைப்பையும் சரிபார்க்கவும்.',
    'Hide password': 'கடவுச்சொல்லை மறை',
    'Show password': 'கடவுச்சொல்லைக் காட்டு'
  },
  hi: {
    'Family Tree Management': 'पारिवारिक वंश-वृक्ष प्रबंधन',
    'Sign in': 'साइन इन',
    'Language': 'भाषा',
    'YOUR FAMILY': 'आपका परिवार',
    'MEMORIES & PLACES': 'यादें और स्थान',
    'TOOLS': 'उपकरण',
    'Overview': 'अवलोकन',
    'Family tree': 'वंश-वृक्ष',
    'Families': 'परिवार',
    'Members': 'सदस्य',
    'Relationships': 'रिश्ते',
    'Marriages': 'विवाह',
    'Generations': 'पीढ़ियाँ',
    'Timeline': 'समयरेखा',
    'Calendar': 'कैलेंडर',
    'Locations': 'स्थान',
    'Family map': 'परिवार का नक्शा',
    'Photos & media': 'फ़ोटो और मीडिया',
    'Documents': 'दस्तावेज़',
    'Reports': 'रिपोर्ट',
    'Search': 'खोजें',
    'Family sharing': 'परिवार के साथ साझा करें',
    'Import & export': 'आयात और निर्यात',
    'Notifications': 'सूचनाएँ',
    'Account settings': 'खाता सेटिंग',
    'Administration': 'प्रशासन',
    'Search your archive': 'अपना संग्रह खोजें',
    'Search family archive': 'परिवार का संग्रह खोजें',
    'Sign out': 'साइन आउट',
    'Your account': 'आपका खाता',
    'MADE FOR FAMILIES': 'परिवारों के लिए बनाया गया',
    'Keep the stories that bring you together.': 'आपको जोड़ने वाली कहानियों को सहेजें।',
    'Preparing your family archive…': 'आपका पारिवारिक संग्रह तैयार हो रहा है…',
    'Restoring your session': 'आपका सत्र पुनर्स्थापित हो रहा है',
    'Loading page': 'पृष्ठ लोड हो रहा है',
    'Account help': 'खाता सहायता',
    'Email instructions': 'ईमेल निर्देश',
    'Account email': 'खाते का ईमेल',
    'Send password reset': 'पासवर्ड रीसेट भेजें',
    'Resend verification': 'सत्यापन दोबारा भेजें',
    'Use a one-time token': 'एक बार उपयोग होने वाला टोकन इस्तेमाल करें',
    'Verification or password-reset token': 'सत्यापन या पासवर्ड रीसेट टोकन',
    'Verify email': 'ईमेल सत्यापित करें',
    'New password (at least 12 characters)': 'नया पासवर्ड (कम से कम 12 अक्षर)',
    'Reset password': 'पासवर्ड रीसेट करें',
    'Change signed-in password': 'लॉग इन खाते का पासवर्ड बदलें',
    'Current password': 'वर्तमान पासवर्ड',
    'Change password': 'पासवर्ड बदलें',
    'Welcome back. Sign in to continue to your family archive.': 'वापसी पर स्वागत है। पारिवारिक संग्रह जारी रखने के लिए साइन इन करें।',
    'Email address': 'ईमेल पता',
    'Password': 'पासवर्ड',
    'Sign in securely': 'सुरक्षित रूप से साइन इन करें',
    'Forgot password or need to verify your email?': 'पासवर्ड भूल गए या ईमेल सत्यापित करना है?',
    'Enter both email and password.': 'ईमेल और पासवर्ड दोनों दर्ज करें।',
    'Login failed. Verify credentials and API availability.': 'लॉगिन विफल हुआ। विवरण और सेवा कनेक्शन जाँचें।',
    'Hide password': 'पासवर्ड छिपाएँ',
    'Show password': 'पासवर्ड दिखाएँ'
  }
};

export const translate = (language: LanguageCode, phrase: string): string =>
  translations[language][phrase] ?? phrase;

type LanguageContextValue = { language: LanguageCode; t: (phrase: string) => string };
const LanguageContext = createContext<LanguageContextValue>({ language: 'en', t: (phrase) => phrase });

export function LanguageProvider({ language, children }: { language: LanguageCode; children: ReactNode }) {
  return (
    <LanguageContext.Provider value={{ language, t: (phrase) => translate(language, phrase) }}>
      {children}
    </LanguageContext.Provider>
  );
}

export function useLanguage() {
  return useContext(LanguageContext);
}
