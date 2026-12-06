import { Alert, Button, Chip, CircularProgress, FormControlLabel, Stack, Switch, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import { useSelector } from 'react-redux';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient, getApiErrorMessage } from '../services/apiClient';
import type { RootState } from '../store/store';

type NotificationPreferences = {
  emailNotificationsEnabled: boolean;
  pushNotificationsEnabled: boolean;
  birthdayRemindersEnabled: boolean;
  anniversaryRemindersEnabled: boolean;
};

type Notification = {
  id: string;
  notificationType: number;
  title: string;
  message: string;
  isRead: boolean;
  notificationDate: string;
};

export default function NotificationsPage() {
  const { t, language } = useLanguage();
  const locale = language === 'ta' ? 'ta-IN' : language === 'hi' ? 'hi-IN' : 'en-GB';
  const userId = useSelector((state: RootState) => state.auth.userId);
  const [notifications, setNotifications] = useState<Notification[]>([]);
  const [message, setMessage] = useState('');
  const [isLoading, setIsLoading] = useState(true);
  const [preferences, setPreferences] = useState<NotificationPreferences | null>(null);
  const [savingPreferences, setSavingPreferences] = useState(false);
  const [preferencesMessage, setPreferencesMessage] = useState('');

  const load = async () => {
    if (!userId) {
      setMessage(t("Log in again to load notifications."));
      setIsLoading(false);
      return;
    }
    try {
      setIsLoading(true);
      const response = await apiClient.get<Notification[]>(`/Notifications/user/${userId}`);
      setNotifications(response.data);
      setMessage('');
    } catch (error) {
      setMessage(getApiErrorMessage(error));
    } finally {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    void load();
    void apiClient.get<NotificationPreferences>('/user-preferences/notifications')
      .then((response) => setPreferences(response.data))
      .catch((error) => setPreferencesMessage(getApiErrorMessage(error)));
  }, [userId]);

  const markRead = async (id: string) => {
    try {
      await apiClient.patch(`/Notifications/${id}/read`);
      await load();
    } catch (error) {
      setMessage(getApiErrorMessage(error));
    }
  };

  const savePreferences = async () => {
    if (!preferences) return;
    setSavingPreferences(true);
    setPreferencesMessage('');
    try {
      await apiClient.put('/user-preferences/notifications', preferences);
      setPreferencesMessage(t('Notification preferences saved.'));
    } catch (error) {
      setPreferencesMessage(getApiErrorMessage(error));
    } finally {
      setSavingPreferences(false);
    }
  };

  const remove = async (id: string) => {
    try {
      await apiClient.delete(`/Notifications/${id}`);
      await load();
    } catch (error) {
      setMessage(getApiErrorMessage(error));
    }
  };

  return (
    <PageCard title={t("Notifications")}>
      <Stack spacing={3}>
        <Stack spacing={1.5} sx={{ p: 2, border: '1px solid', borderColor: 'divider', borderRadius: 2 }}>
          <Typography variant="h6">{t("Notification preferences")}</Typography>
          {preferences ? (
            <>
              <FormControlLabel control={<Switch checked={preferences.emailNotificationsEnabled} onChange={(event) => setPreferences({ ...preferences, emailNotificationsEnabled: event.target.checked })} />} label={t("Email notifications")} />
              <FormControlLabel control={<Switch checked={preferences.pushNotificationsEnabled} onChange={(event) => setPreferences({ ...preferences, pushNotificationsEnabled: event.target.checked })} />} label={t("Realtime notifications")} />
              <FormControlLabel control={<Switch checked={preferences.birthdayRemindersEnabled} onChange={(event) => setPreferences({ ...preferences, birthdayRemindersEnabled: event.target.checked })} />} label={t("Birthday reminders")} />
              <FormControlLabel control={<Switch checked={preferences.anniversaryRemindersEnabled} onChange={(event) => setPreferences({ ...preferences, anniversaryRemindersEnabled: event.target.checked })} />} label={t("Anniversary reminders")} />
              <Button variant="contained" onClick={() => void savePreferences()} disabled={savingPreferences}>
                {savingPreferences ? <CircularProgress size={20} /> : t('Save preferences')}
              </Button>
            </>
          ) : <Typography variant="body2" color="text.secondary">{t("Loading preferences…")}</Typography>}
          {preferencesMessage && <Alert severity={preferencesMessage === t('Notification preferences saved.') ? 'success' : 'error'}>{preferencesMessage}</Alert>}
        </Stack>
        {message && <Alert severity="error">{message}</Alert>}
        {isLoading && <Stack alignItems="center" py={4}><CircularProgress /></Stack>}
        {notifications.map((notification) => (
          <Stack key={notification.id} direction={{ xs: 'column', sm: 'row' }} spacing={2} alignItems={{ sm: 'center' }} sx={{ p: 2, border: '1px solid', borderColor: 'divider', borderRadius: 1 }}>
            <Stack spacing={0.5} sx={{ flex: 1 }}>
              <Stack direction="row" spacing={1} alignItems="center">
                <Typography variant="subtitle1">{t(notification.title)}</Typography>
                <Chip size="small" label={notification.isRead ? t('Read') : t('Unread')} color={notification.isRead ? 'default' : 'primary'} />
              </Stack>
              <Typography variant="body2" color="text.secondary">{t(notification.message)}</Typography>
              <Typography variant="caption">{new Date(notification.notificationDate).toLocaleString(locale)}</Typography>
            </Stack>
            {!notification.isRead && <Button variant="outlined" onClick={() => void markRead(notification.id)}>{t("Mark read")}</Button>}
            <Button color="error" onClick={() => void remove(notification.id)}>{t("Delete")}</Button>
          </Stack>
        ))}
        {!message && notifications.length === 0 && <Typography color="text.secondary">{t("No notifications.")}</Typography>}
      </Stack>
    </PageCard>
  );
}
