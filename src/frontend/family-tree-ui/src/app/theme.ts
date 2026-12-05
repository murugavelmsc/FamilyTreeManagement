import { createTheme } from '@mui/material';

export const theme = createTheme({
  palette: {
    primary: { main: '#045d56' },
    secondary: { main: '#f05d23' },
    background: { default: '#f7f4ea', paper: '#fffdf7' }
  },
  typography: {
    fontFamily: 'Sora, "Noto Sans Tamil", "Noto Sans Devanagari", sans-serif',
    h1: { fontFamily: 'Merriweather, serif', fontWeight: 700 },
    h2: { fontFamily: 'Merriweather, serif', fontWeight: 700 },
    h5: { fontFamily: 'Merriweather, serif', fontWeight: 700 }
  },
  shape: { borderRadius: 14 },
  components: {
    MuiCard: {
      styleOverrides: {
        root: {
          overflow: 'hidden'
        }
      }
    },
    MuiButton: {
      defaultProps: {
        disableElevation: true
      },
      styleOverrides: {
        root: {
          textTransform: 'none',
          borderRadius: 10
        }
      }
    },
    MuiTextField: {
      defaultProps: {
        size: 'small'
      }
    },
    MuiTableContainer: {
      styleOverrides: {
        root: {
          borderRadius: 12
        }
      }
    }
  }
});
