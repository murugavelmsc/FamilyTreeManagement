import { Alert, Button, Chip, CircularProgress, Stack, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import { useSelector } from 'react-redux';
import PageCard from '../components/PageCard';
import { apiClient, getApiErrorMessage } from '../services/apiClient';
import type { RootState } from '../store/store';

type Notification = {
  id: string;
  notificationType: number;
  title: string;
  message: string;
  isRead: boolean;
  notificationDate: string;
};

export default function NotificationsPage() {
  const userId = useSelector((state: RootState) => state.auth.userId);
  const [notifications, setNotifications] = useState<Notification[]>([]);
  const [message, setMessage] = useState('');
  const [isLoading, setIsLoading] = useState(true);

  const load = async () => {
    if (!userId) {
      setMessage('Log in again to load notifications.');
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

  useEffect(() => { void load(); }, [userId]);

  const markRead = async (id: string) => {
    try {
      await apiClient.patch(`/Notifications/${id}/read`);
      await load();
    } catch (error) {
      setMessage(getApiErrorMessage(error));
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
    <PageCard title="Notifications">
      <Stack spacing={2}>
        {message && <Alert severity="error">{message}</Alert>}
        {isLoading && <Stack alignItems="center" py={4}><CircularProgress /></Stack>}
        {notifications.map((notification) => (
          <Stack key={notification.id} direction={{ xs: 'column', sm: 'row' }} spacing={2} alignItems={{ sm: 'center' }} sx={{ p: 2, border: '1px solid', borderColor: 'divider', borderRadius: 1 }}>
            <Stack spacing={0.5} sx={{ flex: 1 }}>
              <Stack direction="row" spacing={1} alignItems="center">
                <Typography variant="subtitle1">{notification.title}</Typography>
                <Chip size="small" label={notification.isRead ? 'Read' : 'Unread'} color={notification.isRead ? 'default' : 'primary'} />
              </Stack>
              <Typography variant="body2" color="text.secondary">{notification.message}</Typography>
              <Typography variant="caption">{new Date(notification.notificationDate).toLocaleString()}</Typography>
            </Stack>
            {!notification.isRead && <Button variant="outlined" onClick={() => void markRead(notification.id)}>Mark read</Button>}
            <Button color="error" onClick={() => void remove(notification.id)}>Delete</Button>
          </Stack>
        ))}
        {!message && notifications.length === 0 && <Typography color="text.secondary">No notifications.</Typography>}
      </Stack>
    </PageCard>
  );
}
