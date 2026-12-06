import React from 'react';
import ReactDOM from 'react-dom/client';
import { Provider } from 'react-redux';
import { BrowserRouter } from 'react-router-dom';
import { CssBaseline, ThemeProvider, useMediaQuery } from '@mui/material';
import { useEffect, useMemo, useState } from 'react';
import App from './App';
import { store } from './store/store';
import { createAppTheme } from './app/theme';
import './styles.css';

function ThemedApplication() {
  const prefersDark = useMediaQuery('(prefers-color-scheme: dark)');
  const [preference, setPreference] = useState<'light' | 'dark' | 'system'>(() => {
    const saved = localStorage.getItem('family-tree-theme');
    return saved === 'light' || saved === 'dark' ? saved : 'system';
  });
  useEffect(() => {
    const syncTheme = () => {
      const saved = localStorage.getItem('family-tree-theme');
      setPreference(saved === 'light' || saved === 'dark' ? saved : 'system');
    };
    window.addEventListener('family-tree-settings-changed', syncTheme);
    window.addEventListener('storage', syncTheme);
    return () => {
      window.removeEventListener('family-tree-settings-changed', syncTheme);
      window.removeEventListener('storage', syncTheme);
    };
  }, []);
  const mode: 'light' | 'dark' = preference === 'system' ? (prefersDark ? 'dark' : 'light') : preference;
  const theme = useMemo(() => createAppTheme(mode), [mode]);
  useEffect(() => { document.documentElement.dataset.theme = mode; }, [mode]);
  return <ThemeProvider theme={theme}><CssBaseline /><BrowserRouter><App /></BrowserRouter></ThemeProvider>;
}

ReactDOM.createRoot(document.getElementById('root')!).render(
  <React.StrictMode><Provider store={store}><ThemedApplication /></Provider></React.StrictMode>
);
