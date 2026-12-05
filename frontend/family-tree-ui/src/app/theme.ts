import { createTheme } from '@mui/material';

export const theme = createTheme({
  palette: {
    primary: { main: '#245b46', dark: '#194533', light: '#e4eee7' },
    secondary: { main: '#a66f4f', dark: '#805239', light: '#f3e8df' },
    background: { default: '#f4f6f2', paper: '#ffffff' },
    text: { primary: '#1d2b24', secondary: '#65736b' },
    divider: '#e7ece7',
    success: { main: '#38815f' },
    warning: { main: '#ad773c' }
  },
  typography: {
    fontFamily: '"DM Sans", "Noto Sans Tamil", "Noto Sans Devanagari", sans-serif',
    h1: { fontFamily: '"DM Serif Display", Georgia, serif', fontWeight: 400, letterSpacing: '-0.035em' },
    h2: { fontFamily: '"DM Serif Display", Georgia, serif', fontWeight: 400, letterSpacing: '-0.025em' },
    h3: { fontFamily: '"DM Serif Display", Georgia, serif', fontWeight: 400, letterSpacing: '-0.02em' },
    h4: { fontFamily: '"DM Serif Display", Georgia, serif', fontWeight: 400, letterSpacing: '-0.015em' },
    h5: { fontFamily: '"DM Sans", sans-serif', fontWeight: 700, letterSpacing: '-0.02em' },
    h6: { fontFamily: '"DM Sans", sans-serif', fontWeight: 700 },
    button: { fontWeight: 600 }
  },
  shape: { borderRadius: 12 },
  components: {
    MuiPaper: {
      styleOverrides: {
        root: { backgroundImage: 'none' }
      }
    },
    MuiCard: {
      styleOverrides: {
        root: {
          overflow: 'hidden',
          border: '1px solid #e7ece7',
          boxShadow: '0 2px 8px rgba(27, 47, 36, 0.035)'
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
          borderRadius: 10,
          fontWeight: 600
        }
      }
    },
    MuiOutlinedInput: {
      styleOverrides: {
        root: {
          borderRadius: 10,
          backgroundColor: '#ffffff'
        },
        notchedOutline: { borderColor: '#dfe6df' }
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
          borderRadius: 12,
          border: '1px solid #e7ece7'
        }
      }
    },
    MuiAlert: {
      styleOverrides: {
        root: { borderRadius: 12 }
      }
    }
  }
});
