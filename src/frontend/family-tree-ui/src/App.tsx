import { AppBar, Box, Button, CircularProgress, Container, Menu, MenuItem, Select, Stack, Toolbar, Typography } from '@mui/material';
import type { SelectChangeEvent } from '@mui/material';
import { useEffect, useMemo, useState } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import { Link, Navigate, Route, Routes } from 'react-router-dom';
import LoginPage from './pages/LoginPage';
import DashboardPage from './pages/DashboardPage';
import FamilyManagementPage from './pages/FamilyManagementPage';
import PersonManagementPage from './pages/PersonManagementPage';
import RelationshipManagementPage from './pages/RelationshipManagementPage';
import FamilyTreePage from './pages/FamilyTreePage';
import ReportsPage from './pages/ReportsPage';
import MarriageManagementPage from './pages/MarriageManagementPage';
import FamilyTimelinePage from './pages/FamilyTimelinePage';
import MediaGalleryPage from './pages/MediaGalleryPage';
import LocationManagementPage from './pages/LocationManagementPage';
import FamilyMapPage from './pages/FamilyMapPage';
import GlobalSearchPage from './pages/GlobalSearchPage';
import FamilySharingPage from './pages/FamilySharingPage';
import ImportExportPage from './pages/ImportExportPage';
import FamilyCalendarPage from './pages/FamilyCalendarPage';
import NotificationsPage from './pages/NotificationsPage';
import DocumentManagementPage from './pages/DocumentManagementPage';
import GenerationManagementPage from './pages/GenerationManagementPage';
import AdministrationPage from './pages/AdministrationPage';
import { logout, restoreSession } from './store/authSlice';
import { AppDispatch, RootState } from './store/store';

export type LanguageCode = 'en' | 'ta' | 'hi';

const languageStorageKey = 'family-tree-language';

const navText: Record<LanguageCode, { title: string; login: string; language: string }> = {
  en: {
    title: 'Family Tree Management',
    login: 'Login',
    language: 'Language'
  },
  ta: {
    title: 'குடும்ப மர நிர்வாகம்',
    login: 'உள்நுழை',
    language: 'மொழி'
  },
  hi: {
    title: 'फैमिली ट्री प्रबंधन',
    login: 'लॉगिन',
    language: 'भाषा'
  }
};

type NavigationItem = {
  label: string;
  path?: string;
  available?: boolean;
};

const navigationGroups: Array<{ label: string; items: NavigationItem[] }> = [
  {
    label: 'My Families',
    items: [
      { label: 'Family Tree', path: '/tree', available: true },
      { label: 'Members', path: '/persons', available: true },
      { label: 'Generations', path: '/generations', available: true },
      { label: 'Relationships', path: '/relationships', available: true },
      { label: 'Events', path: '/timeline', available: true },
      { label: 'Timeline', path: '/timeline', available: true },
      { label: 'Photos', path: '/media', available: true },
      { label: 'Documents', path: '/documents', available: true },
      { label: 'Locations', path: '/locations', available: true },
      { label: 'Family Map', path: '/family-map', available: true },
      { label: 'Reports', path: '/reports', available: true },
      { label: 'Import / Export', path: '/import-export', available: true }
    ]
  },
  { label: 'Administration', items: [{ label: 'Users', path: '/administration', available: true }, { label: 'Roles', path: '/administration', available: true }, { label: 'Permissions', path: '/administration', available: true }, { label: 'Relationship Types', path: '/administration', available: true }, { label: 'Event Types', path: '/administration', available: true }, { label: 'Settings', path: '/administration', available: true }] }
];

export default function App() {
  const dispatch = useDispatch<AppDispatch>();
  const { token, email, initialized } = useSelector((state: RootState) => state.auth);

  useEffect(() => {
    // The access token is kept in memory only; restore it from the refresh cookie after a reload.
    void dispatch(restoreSession());
  }, [dispatch]);
  const [language, setLanguage] = useState<LanguageCode>(() => {
    const saved = localStorage.getItem(languageStorageKey);
    if (saved === 'ta' || saved === 'hi' || saved === 'en') {
      return saved;
    }

    return 'en';
  });
  const [menuAnchor, setMenuAnchor] = useState<HTMLElement | null>(null);
  const [openMenu, setOpenMenu] = useState<string | null>(null);
  const [compactMode, setCompactMode] = useState(() => localStorage.getItem('family-tree-compact') === 'true');
  const text = useMemo(() => navText[language], [language]);

  useEffect(() => {
    localStorage.setItem(languageStorageKey, language);
  }, [language]);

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
    setLanguage(event.target.value as LanguageCode);
  };

  const handleMenuOpen = (event: React.MouseEvent<HTMLElement>, label: string) => {
    setMenuAnchor(event.currentTarget);
    setOpenMenu(label);
  };

  const closeMenu = () => {
    setMenuAnchor(null);
    setOpenMenu(null);
  };

  return (
    <Box>
      <AppBar position="sticky" color="transparent" elevation={0} sx={{ backdropFilter: 'blur(8px)' }}>
        <Toolbar sx={{ gap: 1, py: { xs: 0.75, sm: 1 }, minHeight: { xs: 64, sm: 72 }, flexWrap: { xs: 'wrap', lg: 'nowrap' } }}>
          <Typography
            variant="h6"
            sx={{
              flexGrow: 1,
              minWidth: { xs: '100%', lg: 220 },
              maxWidth: { lg: 310 },
              whiteSpace: 'nowrap',
              overflow: 'hidden',
              textOverflow: 'ellipsis'
            }}
          >
            {text.title}
          </Typography>
          <Stack
            direction="row"
            spacing={compactMode ? 0.25 : 1}
            alignItems="center"
            flexWrap="wrap"
            justifyContent="flex-end"
            sx={compactMode ? { '& .MuiButton-root': { px: 0.75, minWidth: 'auto', fontSize: '0.75rem' } } : undefined}
          >
            <Button component={Link} to="/dashboard" color="inherit">Dashboard</Button>
            {navigationGroups.map((group) => (
              <Box key={group.label}>
                <Button color="inherit" onClick={(event) => handleMenuOpen(event, group.label)} aria-haspopup="menu" aria-expanded={openMenu === group.label ? 'true' : undefined}>
                  {group.label}
                </Button>
                <Menu anchorEl={menuAnchor} open={openMenu === group.label} onClose={closeMenu}>
                  {group.items.map((item) => (
                    <MenuItem
                      key={item.label}
                      component={item.available ? Link : 'li'}
                      to={item.available ? item.path : undefined}
                      disabled={!item.available}
                      onClick={closeMenu}
                    >
                      {item.label}
                    </MenuItem>
                  ))}
                </Menu>
              </Box>
            ))}
            <Button component={Link} to="/search" color="inherit">Search</Button>
            <Button component={Link} to="/calendar" color="inherit">Family Calendar</Button>
            {token ? <Button component={Link} to="/notifications" color="inherit">Notifications</Button> : null}
            <Select
              size="small"
              value={language}
              onChange={handleLanguageChange}
              sx={{ minWidth: 110, bgcolor: 'rgba(255,255,255,0.8)' }}
              aria-label={text.language}
            >
              <MenuItem value="en">English</MenuItem>
              <MenuItem value="ta">Tamil</MenuItem>
              <MenuItem value="hi">Hindi</MenuItem>
            </Select>
            {token ? (
              <>
                <Button color="inherit" disableRipple>{email ?? 'User'}</Button>
                <Button variant="contained" onClick={() => dispatch(logout())}>Logout</Button>
              </>
            ) : (
              <Button variant="contained" component={Link} to="/login">{text.login}</Button>
            )}
          </Stack>
        </Toolbar>
      </AppBar>
      <Container sx={{ py: 4 }} className="page-enter">
        {!initialized ? (
          <Box sx={{ display: 'flex', justifyContent: 'center', py: 6 }}>
            <CircularProgress aria-label="Restoring your session" />
          </Box>
        ) : (
        <Routes>
          <Route path="/" element={<Navigate to="/dashboard" replace />} />
          <Route path="/login" element={<LoginPage />} />
          <Route path="/dashboard" element={<DashboardPage language={language} />} />
          <Route path="/families" element={<FamilyManagementPage />} />
          <Route path="/persons" element={<PersonManagementPage />} />
          <Route path="/relationships" element={<RelationshipManagementPage />} />
          <Route path="/tree" element={<FamilyTreePage />} />
          <Route path="/reports" element={<ReportsPage />} />
          <Route path="/marriages" element={<MarriageManagementPage />} />
          <Route path="/timeline" element={<FamilyTimelinePage />} />
          <Route path="/calendar" element={<FamilyCalendarPage />} />
          <Route path="/media" element={<MediaGalleryPage />} />
          <Route path="/locations" element={<LocationManagementPage />} />
          <Route path="/family-map" element={<FamilyMapPage />} />
          <Route path="/search" element={<GlobalSearchPage />} />
          <Route path="/sharing" element={<FamilySharingPage />} />
          <Route path="/import-export" element={<ImportExportPage />} />
          <Route path="/notifications" element={<NotificationsPage />} />
          <Route path="/documents" element={<DocumentManagementPage />} />
          <Route path="/generations" element={<GenerationManagementPage />} />
          <Route path="/administration" element={<AdministrationPage />} />
        </Routes>
        )}
      </Container>
    </Box>
  );
}
