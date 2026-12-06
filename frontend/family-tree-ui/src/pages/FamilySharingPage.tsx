import { Alert, Autocomplete, Box, Button, Chip, Divider, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient } from '../services/apiClient';

type FamilyOption = { id: string; familyName: string };
type Share = {
  id: string;
  sharedWithUserId: string;
  accessLevel: number;
  expiryDate?: string;
  notes?: string;
};

const accessLevels = [
  { value: 2, label: 'Family Admin' },
  { value: 3, label: 'Editor' },
  { value: 4, label: 'Contributor' },
  { value: 5, label: 'Viewer' },
  { value: 6, label: 'Guest' }
];

export default function FamilySharingPage() {
  const { t } = useLanguage();
  const [families, setFamilies] = useState<FamilyOption[]>([]);
  const [family, setFamily] = useState<FamilyOption | null>(null);
  const [userId, setUserId] = useState('');
  const [accessLevel, setAccessLevel] = useState(5);
  const [expiryDate, setExpiryDate] = useState('');
  const [notes, setNotes] = useState('');
  const [shares, setShares] = useState<Share[]>([]);
  const [shareAccessDraft, setShareAccessDraft] = useState<Record<string, number>>({});
  const [message, setMessage] = useState('');
  const [isLoading, setIsLoading] = useState(false);
  const [isSaving, setIsSaving] = useState(false);

  useEffect(() => {
    apiClient.get<FamilyOption[]>('/Families', { params: { pageNumber: 1, pageSize: 500 } })
      .then((response) => setFamilies(response.data ?? []))
      .catch(() => setMessage(t("Unable to load families.")));
  }, []);

  const loadShares = async () => {
    if (!family) {
      setMessage(t("Choose a family to view its access list."));
      return;
    }
    setIsLoading(true);
    try {
      const response = await apiClient.get<Share[]>(`/FamilySharing/family/${family.id}`);
      setShares(response.data ?? []);
      setShareAccessDraft(Object.fromEntries((response.data ?? []).map(share => [share.id, share.accessLevel])));
      setMessage('');
    } catch {
      setMessage(t("Unable to load family access."));
    } finally {
      setIsLoading(false);
    }
  };

  const updateShare = async (share: Share) => {
    const nextAccess = shareAccessDraft[share.id] ?? share.accessLevel;
    setIsSaving(true);
    try {
      await apiClient.put(`/FamilySharing/${share.id}`, {
        accessLevel: nextAccess,
        expiryDate: share.expiryDate ?? null,
        notes: share.notes ?? null
      });
      await loadShares();
      setMessage(t("Member permissions updated."));
    } catch {
      setMessage(t("Unable to update member permissions."));
    } finally { setIsSaving(false); }
  };

  const removeShare = async (share: Share) => {
    if (!window.confirm(t("Remove this member's family access?"))) return;
    setIsSaving(true);
    try {
      await apiClient.delete(`/FamilySharing/${share.id}`);
      setShares(current => current.filter(item => item.id !== share.id));
      setMessage(t("Family access removed."));
    } catch {
      setMessage(t("Unable to remove family access."));
    } finally { setIsSaving(false); }
  };

  const shareFamily = async () => {
    if (!family || !userId.trim()) {
      setMessage(t("Choose a family and enter the recipient user ID."));
      return;
    }
    setIsSaving(true);
    setMessage('');
    try {
      await apiClient.post('/FamilySharing', {
        familyId: family.id,
        sharedWithUserId: userId.trim(),
        accessLevel,
        expiryDate: expiryDate || null,
        notes: notes || null
      });
      setUserId('');
      setNotes('');
      await loadShares();
      setMessage(t("Family access granted successfully."));
    } catch {
      setMessage(t("Unable to update family access. Check the recipient ID and your permissions."));
    } finally {
      setIsSaving(false);
    }
  };

  return (
    <PageCard title={t("Family Sharing")}>
      <Stack spacing={3}>
        <Typography variant="body2" color="text.secondary">
          Invite relatives to collaborate on your archive and choose what level of access they should have.
        </Typography>
        <Autocomplete
          options={families}
          value={family}
          onChange={(_, value) => { setFamily(value); setShares([]); setMessage(''); }}
          getOptionLabel={(option) => option.familyName}
          isOptionEqualToValue={(option, value) => option.id === value.id}
          renderInput={(params) => <TextField {...params} label={t("Family")} placeholder={t("Search family names")} />}
        />
        <Divider />
        <Typography variant="subtitle2" sx={{ fontWeight: 700 }}>{t("Grant access")}</Typography>
        <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' }, gap: 2 }}>
          <TextField
            label={t("Recipient user ID")}
            value={userId}
            onChange={(event) => setUserId(event.target.value)}
            fullWidth
            helperText={t("Enter the account ID of the person you want to invite.")}
          />
          <TextField select label={t("Access level")} value={accessLevel} onChange={(event) => setAccessLevel(Number(event.target.value))} fullWidth>
            {accessLevels.map((level) => <MenuItem key={level.value} value={level.value}>{t(level.label)}</MenuItem>)}
          </TextField>
        </Box>
        <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' }, gap: 2 }}>
          <TextField type="date" label={t("Access expires (optional)")} value={expiryDate} onChange={(event) => setExpiryDate(event.target.value)} InputLabelProps={{ shrink: true }} fullWidth />
          <TextField label={t("Note (optional)")} value={notes} onChange={(event) => setNotes(event.target.value)} fullWidth />
        </Box>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1.25}>
          <Button variant="contained" onClick={() => void shareFamily()} disabled={!family || !userId.trim() || isSaving}>
            {isSaving ? 'Saving…' : 'Grant access'}
          </Button>
          <Button variant="outlined" onClick={() => void loadShares()} disabled={!family || isLoading}>
            {isLoading ? 'Loading…' : 'Refresh access list'}
          </Button>
        </Stack>
        {message && <Alert severity={message.startsWith('Unable') ? 'error' : 'success'}>{message}</Alert>}
        <Divider />
        <Stack direction="row" justifyContent="space-between" alignItems="center">
          <Typography variant="subtitle1" sx={{ fontWeight: 700 }}>{t("People with access")}</Typography>
          <Chip size="small" label={shares.length} />
        </Stack>
        {shares.length ? shares.map((share) => (
          <Paper key={share.id} variant="outlined" sx={{ p: 1.75, borderRadius: 2 }}>
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1} alignItems={{ sm: 'center' }}>
              <Box sx={{ flex: 1, minWidth: 0 }}>
                <Typography variant="body2" sx={{ fontWeight: 700, overflowWrap: 'anywhere' }}>{share.sharedWithUserId}</Typography>
                {share.notes && <Typography variant="caption" color="text.secondary">{share.notes}</Typography>}
              </Box>
              <TextField select size="small" label={t("Access level")} value={shareAccessDraft[share.id] ?? share.accessLevel}
                onChange={event => setShareAccessDraft(current => ({ ...current, [share.id]: Number(event.target.value) }))}
                sx={{ minWidth: 150 }}>
                {accessLevels.map(level => <MenuItem key={level.value} value={level.value}>{t(level.label)}</MenuItem>)}
              </TextField>
              <Typography variant="caption" color="text.secondary">
                {share.expiryDate ? `Expires ${new Date(share.expiryDate).toLocaleDateString()}` : t('No expiry')}
              </Typography>
              <Button size="small" onClick={() => void updateShare(share)} disabled={isSaving || (shareAccessDraft[share.id] ?? share.accessLevel) === share.accessLevel}>{t("Save")}</Button>
              <Button size="small" color="error" onClick={() => void removeShare(share)} disabled={isSaving}>{t("Remove")}</Button>
            </Stack>
          </Paper>
        )) : (
          <Box sx={{ py: 3, textAlign: 'center', border: '1px dashed', borderColor: 'divider', borderRadius: 2 }}>
            <Typography variant="body2" color="text.secondary">{family ? 'No one has been granted access to this family yet.' : 'Choose a family to manage sharing permissions.'}</Typography>
          </Box>
        )}
      </Stack>
    </PageCard>
  );
}
