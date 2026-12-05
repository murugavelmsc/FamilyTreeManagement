import CelebrationIcon from '@mui/icons-material/Celebration';
import CakeIcon from '@mui/icons-material/Cake';
import FavoriteIcon from '@mui/icons-material/Favorite';
import ParkIcon from '@mui/icons-material/Park';
import PeopleIcon from '@mui/icons-material/People';
import { Alert, Box, Button, Chip, CircularProgress, Grid2, Paper, Stack, Typography } from '@mui/material';
import type { ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { useEffect, useMemo, useState } from 'react';
import type { LanguageCode } from '../App';
import { fetchDashboardMetrics, type DashboardMetrics } from '../services/dashboardService';

type DashboardPageProps = {
  language: LanguageCode;
};

type EventText = {
  title: string;
  subtitle: string;
  dateLabel: string;
  peopleLabel: string;
  cta: string;
};

const copy: Record<LanguageCode, {
  heroTitle: string;
  heroSubtitle: string;
  todayBadge: string;
  loadingText: string;
  fallbackText: string;
  cards: {
    birthday: EventText;
    wedding: EventText;
    outing: EventText;
    functions: EventText;
  };
}> = {
  en: {
    heroTitle: 'Family Moments Dashboard',
    heroSubtitle: 'Stay ahead of celebrations and keep every meaningful event visible for your whole family.',
    todayBadge: 'Today Highlights',
    loadingText: 'Loading live family event insights...',
    fallbackText: 'Live metrics are unavailable right now. Login and check backend API status.',
    cards: {
      birthday: {
        title: 'Birthday Anniversaries',
        subtitle: 'Celebrate members with upcoming birthdays in the next 14 days.',
        dateLabel: 'Upcoming',
        peopleLabel: 'Members',
        cta: 'Prepare Wishes'
      },
      wedding: {
        title: 'Wedding Anniversaries',
        subtitle: 'Track couples and milestones to plan greetings and family meetups.',
        dateLabel: 'This Month',
        peopleLabel: 'Couples',
        cta: 'Plan Celebration'
      },
      outing: {
        title: 'Family Outing',
        subtitle: 'Coordinate next trip with preferred venues, travel slots, and attendees.',
        dateLabel: 'Next Trip',
        peopleLabel: 'Participants',
        cta: 'View Itinerary'
      },
      functions: {
        title: 'Family Functions',
        subtitle: 'Manage puja, naming ceremony, reunion, and custom family events.',
        dateLabel: 'Scheduled',
        peopleLabel: 'Events',
        cta: 'Open Calendar'
      }
    }
  },
  ta: {
    heroTitle: 'குடும்ப நிகழ்வுகள் டாஷ்போர்டு',
    heroSubtitle: 'வரவிருக்கும் கொண்டாட்டங்களை முன்னதாக அறிந்து குடும்பத்தின் முக்கிய நிகழ்வுகளை ஒரே இடத்தில் கண்காணிக்கவும்.',
    todayBadge: 'இன்றைய முக்கியங்கள்',
    loadingText: 'நிகழ்நேர குடும்ப தரவுகள் ஏற்றப்படுகிறது...',
    fallbackText: 'நிகழ்நேர அளவைகள் தற்போது கிடைக்கவில்லை. உள்நுழைந்து API நிலையை சரிபார்க்கவும்.',
    cards: {
      birthday: {
        title: 'பிறந்தநாள் நினைவுநாள்',
        subtitle: 'அடுத்த 14 நாட்களில் வரும் குடும்ப உறுப்பினர்களின் பிறந்தநாள்களைப் பாருங்கள்.',
        dateLabel: 'வரவிருக்கும்',
        peopleLabel: 'உறுப்பினர்கள்',
        cta: 'வாழ்த்து தயாரிக்க'
      },
      wedding: {
        title: 'திருமண ஆண்டு நாள்',
        subtitle: 'தம்பதிகளின் ஆண்டுவிழாக்களை கண்காணித்து கொண்டாட்டத்தை திட்டமிடுங்கள்.',
        dateLabel: 'இந்த மாதம்',
        peopleLabel: 'தம்பதிகள்',
        cta: 'கொண்டாட்டம் திட்டமிட'
      },
      outing: {
        title: 'குடும்ப சுற்றுலா',
        subtitle: 'அடுத்த பயணத்திற்கான இடம், தேதி, பங்கேற்பாளர்களை ஒருங்கிணைக்கவும்.',
        dateLabel: 'அடுத்த பயணம்',
        peopleLabel: 'பங்கேற்பாளர்கள்',
        cta: 'பயண திட்டம்'
      },
      functions: {
        title: 'குடும்ப விழாக்கள்',
        subtitle: 'பூஜை, பெயரிடும் விழா, சந்திப்பு போன்ற நிகழ்வுகளை நிர்வகிக்கவும்.',
        dateLabel: 'திட்டமிடப்பட்டது',
        peopleLabel: 'நிகழ்வுகள்',
        cta: 'காலண்டர் திறக்க'
      }
    }
  },
  hi: {
    heroTitle: 'फैमिली मोमेंट्स डैशबोर्ड',
    heroSubtitle: 'आने वाले समारोह पहले से देखें और पूरे परिवार के महत्वपूर्ण कार्यक्रम एक जगह संभालें।',
    todayBadge: 'आज की मुख्य बातें',
    loadingText: 'लाइव पारिवारिक डेटा लोड हो रहा है...',
    fallbackText: 'लाइव मेट्रिक्स अभी उपलब्ध नहीं हैं। लॉगिन करें और API स्थिति जांचें।',
    cards: {
      birthday: {
        title: 'जन्मदिन वर्षगांठ',
        subtitle: 'अगले 14 दिनों में आने वाले परिवार के जन्मदिन ट्रैक करें।',
        dateLabel: 'आगामी',
        peopleLabel: 'सदस्य',
        cta: 'शुभकामनाएं तैयार करें'
      },
      wedding: {
        title: 'विवाह वर्षगांठ',
        subtitle: 'युगल और माइलस्टोन ट्रैक करें ताकि समय पर बधाई और मिलन हो सके।',
        dateLabel: 'इस महीने',
        peopleLabel: 'युगल',
        cta: 'समारोह प्लान करें'
      },
      outing: {
        title: 'फैमिली आउटिंग',
        subtitle: 'अगली यात्रा के लिए स्थान, समय और प्रतिभागियों का समन्वय करें।',
        dateLabel: 'अगली यात्रा',
        peopleLabel: 'प्रतिभागी',
        cta: 'यात्रा देखें'
      },
      functions: {
        title: 'पारिवारिक कार्यक्रम',
        subtitle: 'पूजा, नामकरण, री-यूनियन और अन्य कार्यक्रमों को व्यवस्थित करें।',
        dateLabel: 'निर्धारित',
        peopleLabel: 'कार्यक्रम',
        cta: 'कैलेंडर खोलें'
      }
    }
  }
};

const emptyMetrics: DashboardMetrics = {
  birthday: { date: '--', count: 0 },
  wedding: { date: '--', count: 0 },
  outing: { date: '--', count: 0 },
  functions: { date: '--', count: 0 },
  totalFamilyMembers: 0,
  livingMembers: 0,
  deceasedMembers: 0,
  generations: 0,
  countries: 0,
  cities: 0,
  families: 0,
  membersByGeneration: [],
  membersByGender: [],
  membersByCountry: [],
  membersByCity: [],
  birthsByYear: [],
  deathsByYear: [],
  familyGrowth: [],
  migrationMap: []
};

const locales: Record<LanguageCode, string> = {
  en: 'en-GB',
  ta: 'ta-IN',
  hi: 'hi-IN'
};

function localizeMetricDate(value: string, language: LanguageCode): string {
  if (value === '--') {
    return value;
  }

  const parsed = new Date(value);
  if (Number.isNaN(parsed.getTime())) {
    return value;
  }

  return parsed.toLocaleDateString(locales[language], { day: '2-digit', month: 'short' });
}

export default function DashboardPage({ language }: DashboardPageProps) {
  const text = copy[language];
  const [metrics, setMetrics] = useState<DashboardMetrics>(emptyMetrics);
  const [loading, setLoading] = useState(true);
  const [dataIssue, setDataIssue] = useState(false);

  useEffect(() => {
    let active = true;

    const load = async () => {
      setLoading(true);
      const next = await fetchDashboardMetrics();

      if (!active) {
        return;
      }

      setMetrics(next);
      setDataIssue(next.totalFamilyMembers === 0 && next.birthday.count === 0 && next.wedding.count === 0 && next.outing.count === 0 && next.functions.count === 0);
      setLoading(false);
    };

    load();

    return () => {
      active = false;
    };
  }, []);

  const localizedMetrics = useMemo(
    () => ({
      birthday: { ...metrics.birthday, date: localizeMetricDate(metrics.birthday.date, language) },
      wedding: { ...metrics.wedding, date: localizeMetricDate(metrics.wedding.date, language) },
      outing: { ...metrics.outing, date: localizeMetricDate(metrics.outing.date, language) },
      functions: { ...metrics.functions, date: localizeMetricDate(metrics.functions.date, language) }
    }),
    [language, metrics]
  );

  return (
    <Stack spacing={3}>
      <Paper
        elevation={0}
        className="dashboard-hero"
        sx={{ p: { xs: 3, md: 4 }, borderRadius: 4, border: '1px solid rgba(4,93,86,0.15)' }}
      >
        <Stack spacing={1.5}>
          <Chip label={text.todayBadge} icon={<CelebrationIcon />} sx={{ width: 'fit-content', fontWeight: 700 }} color="secondary" />
          <Typography variant="h4" sx={{ fontFamily: 'Merriweather, serif', fontWeight: 700 }}>
            {text.heroTitle}
          </Typography>
          <Typography sx={{ maxWidth: 760, opacity: 0.9 }}>{text.heroSubtitle}</Typography>
        </Stack>
      </Paper>

      {loading ? (
        <Stack direction="row" spacing={1.5} alignItems="center">
          <CircularProgress size={22} />
          <Typography>{text.loadingText}</Typography>
        </Stack>
      ) : null}

      {!loading && dataIssue ? (
        <Alert severity="info" variant="outlined">{text.fallbackText}</Alert>
      ) : null}

      {!loading && (
        <>
          <Grid2 container spacing={2}>
            <SummaryTile label="Total Family Members" value={metrics.totalFamilyMembers} />
            <SummaryTile label="Living Members" value={metrics.livingMembers} />
            <SummaryTile label="Deceased Members" value={metrics.deceasedMembers} />
            <SummaryTile label="Generations" value={metrics.generations} />
            <SummaryTile label="Countries" value={metrics.countries} />
            <SummaryTile label="Cities" value={metrics.cities} />
          </Grid2>
          <Grid2 container spacing={2}>
            <Grid2 size={{ xs: 12, md: 6 }}><DashboardChart title="Members by Generation" buckets={metrics.membersByGeneration} color="#1976d2" /></Grid2>
            <Grid2 size={{ xs: 12, md: 6 }}><DashboardChart title="Members by Gender" buckets={metrics.membersByGender} color="#c2185b" /></Grid2>
            <Grid2 size={{ xs: 12, md: 6 }}><DashboardChart title="Members by Country" buckets={metrics.membersByCountry} color="#2e7d32" /></Grid2>
            <Grid2 size={{ xs: 12, md: 6 }}><DashboardChart title="Members by City" buckets={metrics.membersByCity} color="#6a1b9a" /></Grid2>
            <Grid2 size={{ xs: 12, md: 6 }}><DashboardChart title="Births and Deaths by Year" buckets={[...metrics.birthsByYear.map(item => ({ ...item, label: `Birth ${item.label}` })), ...metrics.deathsByYear.map(item => ({ ...item, label: `Death ${item.label}` }))]} color="#ed6c02" /></Grid2>
            <Grid2 size={{ xs: 12, md: 6 }}><DashboardChart title="Family Growth" buckets={metrics.familyGrowth} color="#00897b" /></Grid2>
            <Grid2 size={{ xs: 12, md: 6 }}>
              <Paper elevation={0} sx={{ p: 2.5, height: '100%', border: '1px solid rgba(4,93,86,0.15)' }}>
                <Stack spacing={1.5}>
                  <Typography variant="h6">Migration Map</Typography>
                  <Typography variant="body2" color="text.secondary">{metrics.migrationMap.length} geocoded family locations</Typography>
                  <Button component={Link} to="/family-map" variant="outlined">Open Family Map</Button>
                </Stack>
              </Paper>
            </Grid2>
          </Grid2>
        </>
      )}

      <Grid2 container spacing={2.5}>
        <Grid2 size={{ xs: 12, md: 6 }}>
          <EventCard
            icon={<CakeIcon color="secondary" />}
            content={text.cards.birthday}
            dateValue={localizedMetrics.birthday.date}
            countValue={localizedMetrics.birthday.count}
            className="stagger-a"
          />
        </Grid2>
        <Grid2 size={{ xs: 12, md: 6 }}>
          <EventCard
            icon={<FavoriteIcon color="secondary" />}
            content={text.cards.wedding}
            dateValue={localizedMetrics.wedding.date}
            countValue={localizedMetrics.wedding.count}
            className="stagger-b"
          />
        </Grid2>
        <Grid2 size={{ xs: 12, md: 6 }}>
          <EventCard
            icon={<ParkIcon color="secondary" />}
            content={text.cards.outing}
            dateValue={localizedMetrics.outing.date}
            countValue={localizedMetrics.outing.count}
            className="stagger-c"
          />
        </Grid2>
        <Grid2 size={{ xs: 12, md: 6 }}>
          <EventCard
            icon={<PeopleIcon color="secondary" />}
            content={text.cards.functions}
            dateValue={localizedMetrics.functions.date}
            countValue={localizedMetrics.functions.count}
            className="stagger-d"
          />
        </Grid2>
      </Grid2>
    </Stack>
  );
}

function SummaryTile({ label, value }: { label: string; value: number }) {
  return (
    <Grid2 size={{ xs: 12, sm: 6, md: 2.4 }}>
      <Paper elevation={0} sx={{ p: 2, height: '100%', border: '1px solid rgba(4,93,86,0.15)' }}>
        <Typography variant="body2" color="text.secondary">{label}</Typography>
        <Typography variant="h4" sx={{ fontWeight: 700 }}>{value}</Typography>
      </Paper>
    </Grid2>
  );
}

function DashboardChart({ title, buckets, color }: { title: string; buckets: DashboardMetrics['membersByGeneration']; color: string }) {
  const max = Math.max(...buckets.map(bucket => bucket.count), 1);
  return (
    <Paper elevation={0} sx={{ p: 2.5, minHeight: 190, border: '1px solid rgba(4,93,86,0.15)' }}>
      <Typography variant="h6" sx={{ mb: 1.5 }}>{title}</Typography>
      {buckets.length === 0 ? <Typography variant="body2" color="text.secondary">No data available</Typography> : (
        <Stack spacing={1}>
          {buckets.slice(0, 10).map((bucket) => (
            <Stack key={bucket.label} direction="row" spacing={1} alignItems="center">
              <Typography variant="caption" sx={{ width: 92, overflow: 'hidden', textOverflow: 'ellipsis' }}>{bucket.label}</Typography>
              <Box sx={{ flex: 1, height: 12, bgcolor: 'action.hover' }}>
                <Box sx={{ width: `${(bucket.count / max) * 100}%`, height: '100%', bgcolor: color }} />
              </Box>
              <Typography variant="caption" sx={{ width: 24, textAlign: 'right' }}>{bucket.count}</Typography>
            </Stack>
          ))}
        </Stack>
      )}
    </Paper>
  );
}

type EventCardProps = {
  icon: ReactNode;
  content: EventText;
  dateValue: string;
  countValue: number;
  className: string;
};

function EventCard({ icon, content, dateValue, countValue, className }: EventCardProps) {
  return (
    <Paper
      elevation={0}
      className={className}
      sx={{
        p: 2.5,
        borderRadius: 3,
        border: '1px solid rgba(4,93,86,0.15)',
        background: 'linear-gradient(140deg, rgba(255,253,247,0.9), rgba(232,247,243,0.9))'
      }}
    >
      <Stack spacing={2}>
        <Stack direction="row" justifyContent="space-between" alignItems="center">
          <Box>{icon}</Box>
          <Chip label={content.cta} size="small" variant="outlined" />
        </Stack>
        <Typography variant="h6" sx={{ fontWeight: 700 }}>{content.title}</Typography>
        <Typography variant="body2" sx={{ opacity: 0.85 }}>{content.subtitle}</Typography>
        <Stack direction="row" spacing={3}>
          <Box>
            <Typography variant="caption" sx={{ opacity: 0.75 }}>{content.dateLabel}</Typography>
            <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>{dateValue}</Typography>
          </Box>
          <Box>
            <Typography variant="caption" sx={{ opacity: 0.75 }}>{content.peopleLabel}</Typography>
            <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>{countValue}</Typography>
          </Box>
        </Stack>
      </Stack>
    </Paper>
  );
}
