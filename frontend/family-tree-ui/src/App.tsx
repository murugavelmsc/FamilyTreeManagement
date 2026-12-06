import {
  AccountTreeRounded,
  AdminPanelSettingsRounded,
  AutoAwesomeRounded,
  CalendarMonthRounded,
  DescriptionRounded,
  Diversity3Rounded,
  EventRounded,
  FamilyRestroomRounded,
  FavoriteRounded,
  FolderSharedRounded,
  GroupsRounded,
  ImportExportRounded,
  InsightsRounded,
  LocationOnRounded,
  LogoutRounded,
  MapRounded,
  MenuRounded,
  NotificationsRounded,
  PhotoLibraryRounded,
  SearchRounded,
  SettingsRounded,
  SpaceDashboardRounded,
  TimelineRounded,
  TaskAltRounded,
  HistoryRounded,
} from '@mui/icons-material';
import {
  AppBar,
  Avatar,
  Box,
  Button,
  CircularProgress,
  Divider,
  Drawer,
  IconButton,
  List,
  ListItemButton,
  ListItemIcon,
  ListItemText,
  MenuItem,
  Select,
  Stack,
  Toolbar,
  Tooltip,
  Typography,
  useMediaQuery,
  useTheme
} from '@mui/material';
import type { SelectChangeEvent } from '@mui/material';
import type { ReactNode } from 'react';
import { lazy, Suspense, useEffect, useMemo, useState } from 'react';
import { Link, Navigate, Route, Routes, useLocation, useNavigate } from 'react-router-dom';
import { logout, restoreSession } from './store/authSlice';
import { AppDispatch, RootState } from './store/store';
import { useDispatch, useSelector } from 'react-redux';
import { apiClient } from './services/apiClient';
import { LanguageProvider, translate, type LanguageCode } from './i18n';

const LoginPage = lazy(() => import('./pages/LoginPage'));
const AccountRecoveryPage = lazy(() => import('./pages/AccountRecoveryPage'));
const DashboardPage = lazy(() => import('./pages/DashboardPage'));
const FamilyManagementPage = lazy(() => import('./pages/FamilyManagementPage'));
const PersonManagementPage = lazy(() => import('./pages/PersonManagementPage'));
const RelationshipManagementPage = lazy(() => import('./pages/RelationshipManagementPage'));
const FamilyTreePage = lazy(() => import('./pages/FamilyTreePage'));
const ReportsPage = lazy(() => import('./pages/ReportsPage'));
const MarriageManagementPage = lazy(() => import('./pages/MarriageManagementPage'));
const FamilyTimelinePage = lazy(() => import('./pages/FamilyTimelinePage'));
const MediaGalleryPage = lazy(() => import('./pages/MediaGalleryPage'));
const LocationManagementPage = lazy(() => import('./pages/LocationManagementPage'));
const FamilyMapPage = lazy(() => import('./pages/FamilyMapPage'));
const GlobalSearchPage = lazy(() => import('./pages/GlobalSearchPage'));
const FamilySharingPage = lazy(() => import('./pages/FamilySharingPage'));
const FamilyContributionsPage = lazy(() => import('./pages/FamilyContributionsPage'));
const FamilyAuditHistoryPage = lazy(() => import('./pages/FamilyAuditHistoryPage'));
const ImportExportPage = lazy(() => import('./pages/ImportExportPage'));
const FamilyCalendarPage = lazy(() => import('./pages/FamilyCalendarPage'));
const FamilyEventManagementPage = lazy(() => import('./pages/FamilyEventManagementPage'));
const NotificationsPage = lazy(() => import('./pages/NotificationsPage'));
const DocumentManagementPage = lazy(() => import('./pages/DocumentManagementPage'));
const GenerationManagementPage = lazy(() => import('./pages/GenerationManagementPage'));
const AdministrationPage = lazy(() => import('./pages/AdministrationPage'));
const AIFamilyAssistantPage = lazy(() => import('./pages/AIFamilyAssistantPage'));

const languageStorageKey = 'family-tree-language';
const navigationWidth = 264;

type NavigationItem = {
  label: string;
  path: string;
  icon: ReactNode;
};

const navigationSections: Array<{ label: string; items: NavigationItem[] }> = [
  {
    label: 'YOUR FAMILY',
    items: [
      { label: 'Overview', path: '/dashboard', icon: <SpaceDashboardRounded /> },
      { label: 'Family tree', path: '/tree', icon: <AccountTreeRounded /> },
      { label: 'Families', path: '/families', icon: <FamilyRestroomRounded /> },
      { label: 'Members', path: '/persons', icon: <GroupsRounded /> },
      { label: 'Relationships', path: '/relationships', icon: <Diversity3Rounded /> },
      { label: 'Marriages', path: '/marriages', icon: <FavoriteRounded /> },
      { label: 'Generations', path: '/generations', icon: <AccountTreeRounded /> }
    ]
  },
  {
    label: 'MEMORIES & PLACES',
    items: [
      { label: 'Timeline', path: '/timeline', icon: <TimelineRounded /> },
      { label: 'Calendar', path: '/calendar', icon: <CalendarMonthRounded /> },
      { label: 'Events', path: '/events', icon: <EventRounded /> },
      { label: 'Locations', path: '/locations', icon: <LocationOnRounded /> },
      { label: 'Family map', path: '/family-map', icon: <MapRounded /> },
      { label: 'Photos & media', path: '/media', icon: <PhotoLibraryRounded /> },
      { label: 'Documents', path: '/documents', icon: <DescriptionRounded /> }
    ]
  },
  {
    label: 'TOOLS',
    items: [
      { label: 'Reports', path: '/reports', icon: <InsightsRounded /> },
      { label: 'AI Family Assistant', path: '/ai-assistant', icon: <AutoAwesomeRounded /> },
      { label: 'Search', path: '/search', icon: <SearchRounded /> },
      { label: 'Family sharing', path: '/sharing', icon: <FolderSharedRounded /> },
      { label: 'Contribution approvals', path: '/contributions', icon: <TaskAltRounded /> },
      { label: 'Audit history', path: '/audit-history', icon: <HistoryRounded /> },
      { label: 'Import & export', path: '/import-export', icon: <ImportExportRounded /> },
      { label: 'Notifications', path: '/notifications', icon: <NotificationsRounded /> },
      { label: 'Account settings', path: '/account', icon: <SettingsRounded /> },
      { label: 'Administration', path: '/administration', icon: <AdminPanelSettingsRounded /> }
    ]
  }
];

export default function App() {
  const dispatch = useDispatch<AppDispatch>();
  const location = useLocation();
  const navigate = useNavigate();
  const theme = useTheme();
  const isDesktop = useMediaQuery(theme.breakpoints.up('lg'));
  const { token, email, initialized } = useSelector((state: RootState) => state.auth);
  const [language, setLanguage] = useState<LanguageCode>(() => {
    const saved = localStorage.getItem(languageStorageKey);
    return saved === 'ta' || saved === 'hi' || saved === 'en' ? saved : 'en';
  });
  const [compactMode, setCompactMode] = useState(() => localStorage.getItem('family-tree-compact') === 'true');
  const [mobileDrawerOpen, setMobileDrawerOpen] = useState(false);
  const text = useMemo(() => ({ title: translate(language, 'Family Tree Management'), login: translate(language, 'Sign in'), language: translate(language, 'Language') }), [language]);
  const activeItem = navigationSections.flatMap((section) => section.items).find((item) => item.path === location.pathname);
  const pageTitle = activeItem ? translate(language, activeItem.label) : (location.pathname === '/login' ? text.login : text.title);

  useEffect(() => {
    void dispatch(restoreSession());
  }, [dispatch]);

  useEffect(() => {
    localStorage.setItem(languageStorageKey, language);
  }, [language]);

  useEffect(() => {
    apiClient.defaults.headers.common['X-User-Language'] = language;
    document.documentElement.lang = language === 'ta' ? 'ta-IN' : language === 'hi' ? 'hi-IN' : 'en';
    document.documentElement.dir = 'ltr';
  }, [language]);

  useEffect(() => {
    if (!initialized || !token) return;
    let active = true;
    apiClient.get<{ language: string }>('/user-preferences/language')
      .then((response) => {
        const saved = response.data.language;
        if (active && (saved === 'en' || saved === 'ta' || saved === 'hi')) setLanguage(saved);
      })
      .catch(() => {
        // Keep the browser fallback when the preference endpoint is not available.
      });
    return () => { active = false; };
  }, [initialized, token]);

  useEffect(() => {
    const handleSearchShortcut = (event: KeyboardEvent) => {
      if ((event.metaKey || event.ctrlKey) && event.key.toLowerCase() === 'k') {
        event.preventDefault();
        navigate('/search');
      }
    };
    window.addEventListener('keydown', handleSearchShortcut);
    return () => window.removeEventListener('keydown', handleSearchShortcut);
  }, [navigate]);

  useEffect(() => {
    const syncCompactMode = () => setCompactMode(localStorage.getItem('family-tree-compact') === 'true');
    window.addEventListener('family-tree-settings-changed', syncCompactMode);
    window.addEventListener('storage', syncCompactMode);
    return () => {
      window.removeEventListener('family-tree-settings-changed', syncCompactMode);
      window.removeEventListener('storage', syncCompactMode);
    };
  }, []);

  const handleLanguageChange = (event: SelectChangeEvent) => {
    const nextLanguage = event.target.value as LanguageCode;
    setLanguage(nextLanguage);
    if (token) {
      void apiClient.put('/user-preferences/language', { language: nextLanguage }).catch(() => {
        // The browser preference remains active if the API is temporarily unavailable.
      });
    }
  };

  const renderNavigation = () => (
    <Box className="sidebar-content">
      <Box className="sidebar-brand">
        <Box className="brand-mark" aria-hidden="true"><AccountTreeRounded /></Box>
        <Box>
          <Typography className="brand-name">Kinship</Typography>
          <Typography className="brand-caption">FAMILY ARCHIVE</Typography>
        </Box>
      </Box>
      <Divider />
      <Box className="sidebar-scroll">
        {navigationSections.map((section) => (
          <Box key={section.label} className="nav-section">
            <Typography className="nav-section-label">{translate(language, section.label)}</Typography>
            <List disablePadding>
              {section.items.map((item) => (
                <ListItemButton
                  key={item.label}
                  component={Link}
                  to={item.path}
                  selected={location.pathname === item.path}
                  onClick={() => setMobileDrawerOpen(false)}
                  className="nav-item"
                >
                  <ListItemIcon>{item.icon}</ListItemIcon>
                  <ListItemText primary={translate(language, item.label)} />
                </ListItemButton>
              ))}
            </List>
          </Box>
        ))}
      </Box>
      <Box className="sidebar-note">
        <Typography variant="caption" className="sidebar-note-kicker">{translate(language, "MADE FOR FAMILIES")}</Typography>
        <Typography variant="body2">{translate(language, "Keep the stories that bring you together.")}</Typography>
      </Box>
    </Box>
  );

  return (
    <LanguageProvider language={language}>
    <Box className={compactMode ? 'app-frame compact-mode' : 'app-frame'}>
      <AppBar
        position="fixed"
        elevation={0}
        className="app-topbar"
        sx={{
          ml: { lg: `${navigationWidth}px` },
          width: { lg: `calc(100% - ${navigationWidth}px)` }
        }}
      >
        <Toolbar className="topbar-toolbar">
          {!isDesktop && (
            <IconButton
              aria-label={translate(language, "Open navigation")}
              onClick={() => setMobileDrawerOpen(true)}
              className="mobile-menu-button"
            >
              <MenuRounded />
            </IconButton>
          )}
          <Box className="topbar-heading">
            <Typography variant="overline">{translate(language, "FAMILY ARCHIVE")}</Typography>
            <Typography variant="subtitle1">{pageTitle}</Typography>
          </Box>
          <Box className="topbar-spacer" />
          <Button
            component={Link}
            to="/search"
            variant="outlined"
            startIcon={<SearchRounded />}
            className="topbar-search"
            aria-label={translate(language, "Search family archive")}
          >
            <span className="search-label">{translate(language, 'Search your archive')}</span>
            <span className="search-shortcut">Ctrl K</span>
          </Button>
          <Select
            size="small"
            value={language}
            onChange={handleLanguageChange}
            className="language-select"
            aria-label={text.language}
          >
            <MenuItem value="en">English</MenuItem>
            <MenuItem value="ta">தமிழ்</MenuItem>
            <MenuItem value="hi">हिन्दी</MenuItem>
          </Select>
          {token ? (
            <Stack direction="row" spacing={1} alignItems="center" className="account-controls">
              <Avatar className="account-avatar">{email?.charAt(0).toUpperCase() ?? 'U'}</Avatar>
              <Typography className="account-email">{email ?? translate(language, 'Your account')}</Typography>
              <Tooltip title={translate(language, "Sign out")}>
                <IconButton aria-label={translate(language, "Sign out")} onClick={() => dispatch(logout())} className="logout-button">
                  <LogoutRounded />
                </IconButton>
              </Tooltip>
            </Stack>
          ) : location.pathname !== '/login' ? (
            <Button component={Link} to="/login" variant="contained" className="topbar-login">
              {text.login}
            </Button>
          ) : null}
        </Toolbar>
      </AppBar>

      <Drawer
        variant={isDesktop ? 'permanent' : 'temporary'}
        open={isDesktop || mobileDrawerOpen}
        onClose={() => setMobileDrawerOpen(false)}
        ModalProps={{ keepMounted: true }}
        className="app-drawer"
      >
        {renderNavigation()}
      </Drawer>

      <Box component="main" className="app-main">
        <Box className="app-content page-enter">
          {!initialized ? (
            <Box className="route-loading">
              <CircularProgress size={28} aria-label={translate(language, "Restoring your session")} />
              <Typography variant="body2" color="text.secondary">{translate(language, "Preparing your family archive…")}</Typography>
            </Box>
          ) : (
            <Suspense fallback={<Box className="route-loading"><CircularProgress size={26} aria-label={translate(language, "Loading page")} /></Box>}>
              <Routes>
                <Route path="/" element={<Navigate to="/dashboard" replace />} />
                <Route path="/login" element={<LoginPage />} />
                <Route path="/account-recovery" element={<AccountRecoveryPage />} />
                <Route path="/account" element={<AccountRecoveryPage />} />
                <Route path="/dashboard" element={<DashboardPage language={language} />} />
                <Route path="/families" element={<FamilyManagementPage />} />
                <Route path="/persons" element={<PersonManagementPage />} />
                <Route path="/relationships" element={<RelationshipManagementPage />} />
                <Route path="/tree" element={<FamilyTreePage />} />
                <Route path="/reports" element={<ReportsPage />} />
                <Route path="/ai-assistant" element={<AIFamilyAssistantPage />} />
                <Route path="/marriages" element={<MarriageManagementPage />} />
                <Route path="/timeline" element={<FamilyTimelinePage />} />
                <Route path="/calendar" element={<FamilyCalendarPage />} />
                <Route path="/events" element={<FamilyEventManagementPage />} />
                <Route path="/media" element={<MediaGalleryPage />} />
                <Route path="/locations" element={<LocationManagementPage />} />
                <Route path="/family-map" element={<FamilyMapPage />} />
                <Route path="/search" element={<GlobalSearchPage />} />
                <Route path="/sharing" element={<FamilySharingPage />} />
                <Route path="/contributions" element={<FamilyContributionsPage />} />
                <Route path="/audit-history" element={<FamilyAuditHistoryPage />} />
                <Route path="/import-export" element={<ImportExportPage />} />
                <Route path="/notifications" element={<NotificationsPage />} />
                <Route path="/documents" element={<DocumentManagementPage />} />
                <Route path="/generations" element={<GenerationManagementPage />} />
                <Route path="/administration" element={<AdministrationPage />} />
                <Route path="*" element={<Navigate to="/dashboard" replace />} />
              </Routes>
            </Suspense>
          )}
        </Box>
      </Box>
    </Box>
    </LanguageProvider>
  );
}
