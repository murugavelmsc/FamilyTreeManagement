import {
  AccountTreeRounded,
  AddRounded,
  ArrowForwardRounded,
  AutoStoriesRounded,
  CakeRounded,
  CalendarMonthRounded,
  CelebrationRounded,
  Diversity3Rounded,
  EventAvailableRounded,
  FavoriteRounded,
  FamilyRestroomRounded,
  GroupsRounded,
  LocationOnRounded,
  ParkRounded,
  RefreshRounded,
  TimelineRounded
} from '@mui/icons-material';
import {
  Alert,
  Avatar,
  Box,
  Button,
  Chip,
  CircularProgress,
  Grid2,
  Paper,
  Stack,
  Typography
} from '@mui/material';
import type { ReactNode } from 'react';
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { useLanguage, type LanguageCode } from '../i18n';
import { fetchDashboardMetrics, type DashboardBucket, type DashboardMetrics } from '../services/dashboardService';

type DashboardCopy = {
  eyebrow: string;
  title: string;
  subtitle: string;
  createFamily: string;
  exploreTree: string;
  loading: string;
  unavailable: string;
  retry: string;
  emptyTitle: string;
  emptyDescription: string;
  upcoming: string;
  noUpcoming: string;
  families: string;
  members: string;
  generations: string;
  milestones: string;
  quickLinks: string;
};

const copy: Record<LanguageCode, DashboardCopy> = {
  en: {
    eyebrow: 'YOUR FAMILY, IN ONE PLACE',
    title: 'A lifetime of stories, brought together.',
    subtitle: 'A private space to preserve the people, places and moments that make your family yours.',
    createFamily: 'Create a family',
    exploreTree: 'Explore the tree',
    loading: 'Gathering your family overview…',
    unavailable: 'We couldn’t load your family data. Check your connection and try again.',
    retry: 'Try again',
    emptyTitle: 'Your family archive starts here',
    emptyDescription: 'Create a family to begin preserving its people, stories and milestones. You can invite relatives as your archive grows.',
    upcoming: 'Coming up',
    noUpcoming: 'No upcoming milestones yet. Add a birthday, anniversary or family gathering to keep everyone in the loop.',
    families: 'Families',
    members: 'Family members',
    generations: 'Generations',
    milestones: 'Upcoming milestones',
    quickLinks: 'Explore your archive'
  },
  ta: {
    eyebrow: 'உங்கள் குடும்பம், ஒரே இடத்தில்',
    title: 'தலைமுறைகளின் கதைகளை ஒன்றாகச் சேருங்கள்.',
    subtitle: 'உங்கள் குடும்பத்தின் மனிதர்கள், இடங்கள் மற்றும் நினைவுகளைப் பாதுகாக்கும் தனிப்பட்ட இடம்.',
    createFamily: 'குடும்பத்தை உருவாக்கு',
    exploreTree: 'குடும்ப மரத்தைப் பார்',
    loading: 'குடும்ப விவரங்கள் ஏற்றப்படுகின்றன…',
    unavailable: 'குடும்பத் தரவை ஏற்ற முடியவில்லை. இணைப்பைச் சரிபார்த்து மீண்டும் முயற்சிக்கவும்.',
    retry: 'மீண்டும் முயற்சி',
    emptyTitle: 'உங்கள் குடும்ப ஆவணத்தை இங்கே தொடங்குங்கள்',
    emptyDescription: 'குடும்ப உறுப்பினர்கள், கதைகள் மற்றும் முக்கிய நிகழ்வுகளைப் பாதுகாக்க குடும்பத்தை உருவாக்குங்கள்.',
    upcoming: 'வரவிருப்பவை',
    noUpcoming: 'வரவிருக்கும் நிகழ்வுகள் இல்லை. பிறந்தநாள் அல்லது குடும்பச் சந்திப்பைச் சேர்க்கவும்.',
    families: 'குடும்பங்கள்',
    members: 'குடும்ப உறுப்பினர்கள்',
    generations: 'தலைமுறைகள்',
    milestones: 'வரவிருக்கும் நிகழ்வுகள்',
    quickLinks: 'உங்கள் ஆவணத்தைப் பாருங்கள்'
  },
  hi: {
    eyebrow: 'आपका परिवार, एक जगह',
    title: 'पीढ़ियों की कहानियों को साथ संजोएँ।',
    subtitle: 'अपने परिवार के लोगों, स्थानों और यादों को सहेजने की एक निजी जगह।',
    createFamily: 'परिवार बनाएँ',
    exploreTree: 'वंश-वृक्ष देखें',
    loading: 'परिवार का विवरण लोड हो रहा है…',
    unavailable: 'परिवार का डेटा लोड नहीं हो सका। कनेक्शन जाँचकर फिर कोशिश करें।',
    retry: 'फिर कोशिश करें',
    emptyTitle: 'आपका पारिवारिक संग्रह यहाँ से शुरू होता है',
    emptyDescription: 'लोगों, कहानियों और खास पलों को सहेजने के लिए परिवार बनाएँ।',
    upcoming: 'आने वाले कार्यक्रम',
    noUpcoming: 'अभी कोई कार्यक्रम नहीं है। जन्मदिन या पारिवारिक मिलन जोड़ें।',
    families: 'परिवार',
    members: 'परिवार के सदस्य',
    generations: 'पीढ़ियाँ',
    milestones: 'आने वाले अवसर',
    quickLinks: 'अपना संग्रह देखें'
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
  if (value === '--') return value;
  const parsed = new Date(value);
  return Number.isNaN(parsed.getTime())
    ? value
    : parsed.toLocaleDateString(locales[language], { day: 'numeric', month: 'short' });
}

export default function DashboardPage({ language }: { language: LanguageCode }) {
  const { t } = useLanguage();
  const text = copy[language];
  const [metrics, setMetrics] = useState<DashboardMetrics>(emptyMetrics);
  const [loading, setLoading] = useState(true);
  const [dataError, setDataError] = useState(false);
  const [reloadCount, setReloadCount] = useState(0);

  useEffect(() => {
    let active = true;

    const loadMetrics = async () => {
      setLoading(true);
      setDataError(false);
      try {
        const nextMetrics = await fetchDashboardMetrics();
        if (active) setMetrics(nextMetrics);
      } catch {
        if (active) setDataError(true);
      } finally {
        if (active) setLoading(false);
      }
    };

    void loadMetrics();
    return () => { active = false; };
  }, [reloadCount]);

  const eventCount = metrics.birthday.count + metrics.wedding.count + metrics.outing.count + metrics.functions.count;
  const hasFamilyData = metrics.families > 0 || metrics.totalFamilyMembers > 0;
  const dateLabel = new Date().toLocaleDateString(locales[language], {
    weekday: 'long',
    day: 'numeric',
    month: 'long'
  });

  const eventHighlights = [
    { title: t('Birthdays'), count: metrics.birthday.count, date: metrics.birthday.date, icon: <CakeRounded />, tone: 'rose' },
    { title: t('Anniversaries'), count: metrics.wedding.count, date: metrics.wedding.date, icon: <FavoriteRounded />, tone: 'clay' },
    { title: t('Family outings'), count: metrics.outing.count, date: metrics.outing.date, icon: <ParkRounded />, tone: 'green' },
    { title: t('Family events'), count: metrics.functions.count, date: metrics.functions.date, icon: <CelebrationRounded />, tone: 'gold' }
  ];

  return (
    <Stack spacing={{ xs: 3, md: 4 }} className="dashboard-page">
      <Paper elevation={0} className="dashboard-hero">
        <Box className="dashboard-hero-copy">
          <Typography className="dashboard-eyebrow">{text.eyebrow}</Typography>
          <Typography component="h1" className="dashboard-title">{text.title}</Typography>
          <Typography className="dashboard-subtitle">{text.subtitle}</Typography>
          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.25} className="dashboard-hero-actions">
            <Button component={Link} to="/families" variant="contained" startIcon={<AddRounded />} className="hero-primary-action">
              {text.createFamily}
            </Button>
            <Button component={Link} to="/tree" variant="outlined" endIcon={<ArrowForwardRounded />} className="hero-secondary-action">
              {text.exploreTree}
            </Button>
          </Stack>
        </Box>
        <Box className="dashboard-hero-art" aria-hidden="true">
          <Box className="hero-orbit hero-orbit-outer" />
          <Box className="hero-orbit hero-orbit-inner" />
          <Box className="hero-icon-disc"><AccountTreeRounded /></Box>
          <Box className="hero-art-note">
            <AutoStoriesRounded />
            <Typography variant="caption">{t("Every generation, connected")}</Typography>
          </Box>
        </Box>
        <Typography className="dashboard-date">{dateLabel}</Typography>
      </Paper>

      {dataError && (
        <Alert
          severity="warning"
          action={(
            <Button color="inherit" size="small" startIcon={<RefreshRounded />} onClick={() => setReloadCount((count) => count + 1)}>
              {text.retry}
            </Button>
          )}
        >
          {text.unavailable}
        </Alert>
      )}

      <Grid2 container spacing={1.75} className="dashboard-stats">
        <MetricCard label={text.families} value={metrics.families} icon={<FamilyRestroomRounded />} loading={loading || dataError} tone="forest" />
        <MetricCard label={text.members} value={metrics.totalFamilyMembers} icon={<GroupsRounded />} loading={loading || dataError} tone="sage" />
        <MetricCard label={text.generations} value={metrics.generations} icon={<Diversity3Rounded />} loading={loading || dataError} tone="clay" />
        <MetricCard label={text.milestones} value={eventCount} icon={<EventAvailableRounded />} loading={loading || dataError} tone="gold" />
      </Grid2>

      {!loading && !dataError && !hasFamilyData && (
        <Paper elevation={0} className="dashboard-empty">
          <Avatar className="empty-icon"><FamilyRestroomRounded /></Avatar>
          <Box className="empty-copy">
            <Typography component="h2" variant="h5">{text.emptyTitle}</Typography>
            <Typography color="text.secondary">{text.emptyDescription}</Typography>
          </Box>
          <Button component={Link} to="/families" variant="contained" endIcon={<ArrowForwardRounded />}>
            {text.createFamily}
          </Button>
        </Paper>
      )}

      {loading && (
        <Stack direction="row" spacing={1.25} alignItems="center" className="dashboard-loading">
          <CircularProgress size={18} />
          <Typography variant="body2" color="text.secondary">{text.loading}</Typography>
        </Stack>
      )}

      <Grid2 container spacing={2.25} alignItems="stretch">
        <Grid2 size={{ xs: 12, lg: 7 }}>
          <Paper elevation={0} className="dashboard-panel" sx={{ height: '100%' }}>
            <Stack direction="row" justifyContent="space-between" alignItems="flex-start" spacing={2} className="panel-heading">
              <Box>
                <Typography className="panel-eyebrow">{t("FAMILY MOMENTS")}</Typography>
                <Typography component="h2" variant="h5">{text.upcoming}</Typography>
              </Box>
              <Button component={Link} to="/calendar" endIcon={<ArrowForwardRounded />} className="panel-link">
                {t("Open calendar")}
              </Button>
            </Stack>
            {eventHighlights.some((event) => event.count > 0) ? (
              <Stack divider={<Box className="event-divider" />} className="event-list">
                {eventHighlights.filter((event) => event.count > 0).map((event) => (
                  <Stack key={event.title} direction="row" spacing={1.5} alignItems="center" className="event-row">
                    <Avatar className={`event-icon tone-${event.tone}`}>{event.icon}</Avatar>
                    <Box sx={{ flex: 1, minWidth: 0 }}>
                      <Typography fontWeight={600}>{event.title}</Typography>
                      <Typography variant="body2" color="text.secondary">{localizeMetricDate(event.date, language)}</Typography>
                    </Box>
                    <Chip size="small" label={`${event.count} ${t(event.count === 1 ? 'event' : 'events')}`} className="event-count" />
                  </Stack>
                ))}
              </Stack>
            ) : (
              <Box className="events-empty">
                <CalendarMonthRounded />
                <Typography variant="body2" color="text.secondary">
                  {dataError
                    ? 'Upcoming milestones will appear once your archive is connected.'
                    : hasFamilyData
                      ? text.noUpcoming
                      : t("Your family’s birthdays and milestones will appear here.")}
                </Typography>
                <Button component={Link} to="/calendar" size="small" endIcon={<ArrowForwardRounded />}>
                  {t("Plan a family moment")}
                </Button>
              </Box>
            )}
          </Paper>
        </Grid2>

        <Grid2 size={{ xs: 12, lg: 5 }}>
          <Paper elevation={0} className="dashboard-panel snapshot-panel" sx={{ height: '100%' }}>
            <Stack direction="row" spacing={1.25} alignItems="center" className="panel-heading">
              <Avatar className="snapshot-icon"><AccountTreeRounded /></Avatar>
              <Box>
                <Typography className="panel-eyebrow">{t("AT A GLANCE")}</Typography>
                <Typography component="h2" variant="h5">{t("Your family snapshot")}</Typography>
              </Box>
            </Stack>
            {metrics.membersByGeneration.length > 0 ? (
              <GenerationBars buckets={metrics.membersByGeneration} />
            ) : (
              <Box className="snapshot-empty">
                <Typography variant="body2" color="text.secondary">
                  {dataError
                    ? t("Your family snapshot will appear once your archive is connected.")
                    : hasFamilyData
                      ? t("As your family tree grows, a generation-by-generation view will take shape here.")
                      : t("Build your first tree to see how your family spans generations.")}
                </Typography>
                <Button component={Link} to="/tree" size="small" endIcon={<ArrowForwardRounded />}>
                  {t("View family tree")}
                </Button>
              </Box>
            )}
          </Paper>
        </Grid2>
      </Grid2>

      <Box>
        <Stack direction="row" justifyContent="space-between" alignItems="baseline" sx={{ mb: 1.5 }}>
          <Box>
            <Typography className="panel-eyebrow">{t("MAKE IT YOURS")}</Typography>
            <Typography component="h2" variant="h5">{text.quickLinks}</Typography>
          </Box>
        </Stack>
        <Grid2 container spacing={1.5}>
          <QuickLink title={t("Family tree")} description={t("See how everyone connects")} to="/tree" icon={<AccountTreeRounded />} />
          <QuickLink title={t("People & profiles")} description={t("Remember every family member")} to="/persons" icon={<GroupsRounded />} />
          <QuickLink title={t("Stories & timeline")} description={t("Keep life’s moments in order")} to="/timeline" icon={<TimelineRounded />} />
          <QuickLink title={t("Places & origins")} description={t("Explore the places you share")} to="/family-map" icon={<LocationOnRounded />} />
        </Grid2>
      </Box>
    </Stack>
  );
}

function MetricCard({
  label,
  value,
  icon,
  loading,
  tone
}: {
  label: string;
  value: number;
  icon: ReactNode;
  loading: boolean;
  tone: string;
}) {
  return (
    <Grid2 size={{ xs: 6, md: 3 }}>
      <Paper elevation={0} className="metric-card">
        <Avatar className={`metric-icon tone-${tone}`}>{icon}</Avatar>
        <Typography className="metric-value">{loading ? '—' : value.toLocaleString()}</Typography>
        <Typography className="metric-label">{label}</Typography>
      </Paper>
    </Grid2>
  );
}

function GenerationBars({ buckets }: { buckets: DashboardBucket[] }) {
  const visibleBuckets = buckets.slice(0, 5);
  const maxValue = Math.max(...visibleBuckets.map((bucket) => bucket.count), 1);

  return (
    <Stack spacing={1.5} className="generation-bars">
      {visibleBuckets.map((bucket) => (
        <Box key={bucket.label}>
          <Stack direction="row" justifyContent="space-between" sx={{ mb: 0.6 }}>
            <Typography variant="body2">{bucket.label}</Typography>
            <Typography variant="body2" fontWeight={700}>{bucket.count}</Typography>
          </Stack>
          <Box className="generation-track">
            <Box className="generation-fill" sx={{ width: `${(bucket.count / maxValue) * 100}%` }} />
          </Box>
        </Box>
      ))}
    </Stack>
  );
}

function QuickLink({ title, description, to, icon }: { title: string; description: string; to: string; icon: ReactNode }) {
  return (
    <Grid2 size={{ xs: 12, sm: 6, xl: 3 }}>
      <Paper component={Link} to={to} elevation={0} className="quick-link">
        <Avatar className="quick-link-icon">{icon}</Avatar>
        <Box sx={{ flex: 1, minWidth: 0 }}>
          <Typography fontWeight={700}>{title}</Typography>
          <Typography variant="body2" color="text.secondary">{description}</Typography>
        </Box>
        <ArrowForwardRounded className="quick-link-arrow" />
      </Paper>
    </Grid2>
  );
}
