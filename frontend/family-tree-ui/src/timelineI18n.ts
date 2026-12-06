import type { LanguageCode } from './i18n';

const translations: Record<Exclude<LanguageCode, 'en'>, Record<string, string>> = {
  ta: {
    'Search timeline': 'காலவரிசையில் தேடுங்கள்',
    'Event type': 'நிகழ்வு வகை',
    'All event types': 'அனைத்து நிகழ்வு வகைகளும்',
    'Year': 'ஆண்டு',
    'All years': 'அனைத்து ஆண்டுகளும்',
    'milestones': 'முக்கிய நிகழ்வுகள்',
    'years represented': 'ஆண்டுகள்',
    'Clear filters': 'வடிகட்டிகளை அழிக்கவும்',
    'No milestones match these filters.': 'இந்த வடிகட்டிகளுக்கு பொருந்தும் நிகழ்வுகள் இல்லை',
    'Family member': 'குடும்ப உறுப்பினர்',
    'Birth': 'பிறப்பு',
    'Marriage': 'திருமணம்',
    'Death': 'இறப்பு',
    'Divorce': 'விவாகரத்து',
    'Graduation': 'பட்டமளிப்பு',
    'Migration': 'குடிபெயர்வு',
    'Employment': 'வேலைவாய்ப்பு',
    'Military Service': 'இராணுவ சேவை',
    'Anniversary': 'ஆண்டு நிறைவு',
    'Family Reunion': 'குடும்ப சந்திப்பு',
    'Other': 'மற்றவை',
    'Event': 'நிகழ்வு'
  },
  hi: {
    'Search timeline': 'समयरेखा में खोजें',
    'Event type': 'कार्यक्रम का प्रकार',
    'All event types': 'सभी कार्यक्रम प्रकार',
    'Year': 'वर्ष',
    'All years': 'सभी वर्ष',
    'milestones': 'महत्वपूर्ण घटनाएँ',
    'years represented': 'वर्ष',
    'Clear filters': 'फ़िल्टर साफ़ करें',
    'No milestones match these filters.': 'इन फ़िल्टरों से कोई घटना मेल नहीं खाती।',
    'Family member': 'परिवार का सदस्य',
    'Birth': 'जन्म',
    'Marriage': 'विवाह',
    'Death': 'मृत्यु',
    'Divorce': 'तलाक',
    'Graduation': 'स्नातक',
    'Migration': 'प्रवास',
    'Employment': 'रोज़गार',
    'Military Service': 'सैन्य सेवा',
    'Anniversary': 'वर्षगाँठ',
    'Family Reunion': 'पारिवारिक मिलन',
    'Other': 'अन्य',
    'Event': 'कार्यक्रम'
  }
};

export const translateTimeline = (language: LanguageCode, phrase: string) =>
  language === 'en' ? phrase : translations[language][phrase] ?? phrase;
