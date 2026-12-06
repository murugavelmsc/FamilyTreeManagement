import { Alert, Autocomplete, Box, Button, Chip, MenuItem, Paper, Stack, TextField, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient } from '../services/apiClient';

type FamilyOption = { id: string; familyName: string };
type Proposal = { firstName: string; middleName?: string | null; lastName: string; gender: number; dateOfBirth?: string | null; notes?: string | null };
type Contribution = {
  id: string; submittedByUserId: string; proposedData: string; status: number;
  submittedAt: string; reviewNote?: string | null;
};
type ContributionResponse = { canReview: boolean; contributions: Contribution[] };

const statusLabels: Record<number, string> = { 1: 'Pending review', 2: 'Approved', 3: 'Rejected' };

export default function FamilyContributionsPage() {
  const { t } = useLanguage();
  const [families, setFamilies] = useState<FamilyOption[]>([]);
  const [family, setFamily] = useState<FamilyOption | null>(null);
  const [items, setItems] = useState<Contribution[]>([]);
  const [canReview, setCanReview] = useState(false);
  const [draft, setDraft] = useState<Proposal>({ firstName: '', lastName: '', gender: 0 });
  const [message, setMessage] = useState('');
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    apiClient.get<FamilyOption[]>('/Families', { params: { pageNumber: 1, pageSize: 500 } })
      .then(response => setFamilies(response.data ?? []))
      .catch(() => setMessage(t('Unable to load families.')));
  }, []);

  const loadContributions = async (selected: FamilyOption | null) => {
    setFamily(selected); setItems([]); setMessage('');
    if (!selected) return;
    try {
      const response = await apiClient.get<ContributionResponse>(`/FamilyContributions/family/${selected.id}`);
      setItems(response.data.contributions ?? []);
      setCanReview(response.data.canReview);
    } catch {
      setMessage(t('Unable to load family contributions.'));
    }
  };

  const submit = async () => {
    if (!family || !draft.firstName.trim() || !draft.lastName.trim()) return;
    setBusy(true); setMessage('');
    try {
      await apiClient.post(`/FamilyContributions/family/${family.id}`, draft);
      setDraft({ firstName: '', lastName: '', gender: 0 });
      setMessage(t('Contribution submitted for approval.'));
      await loadContributions(family);
    } catch (error: any) {
      setMessage(error?.response?.data?.message ?? t('Unable to submit contribution. Check your family permissions.'));
    } finally { setBusy(false); }
  };

  const review = async (item: Contribution, approve: boolean) => {
    if (!family) return;
    const reviewNote = window.prompt(t('Optional review note')) ?? '';
    setBusy(true); setMessage('');
    try {
      await apiClient.post(`/FamilyContributions/${item.id}/review`, { approve, reviewNote });
      setMessage(approve ? t('Contribution approved and added to the family.') : t('Contribution rejected.'));
      await loadContributions(family);
    } catch (error: any) {
      setMessage(error?.response?.data?.message ?? t('Unable to review contribution.'));
    } finally { setBusy(false); }
  };

  return (
    <PageCard title={t('Privacy and contribution approvals')}>
      <Stack spacing={3}>
        <Typography color="text.secondary">{t('Contributors can suggest new family members. Family editors, admins and owners review suggestions before they become part of the family tree.')}</Typography>
        <Autocomplete options={families} value={family} onChange={(_, value) => void loadContributions(value)}
          getOptionLabel={option => option.familyName} isOptionEqualToValue={(option, value) => option.id === value.id}
          renderInput={params => <TextField {...params} label={t('Family')} placeholder={t('Choose a family')} />} />
        {family && <>
          <Paper variant="outlined" sx={{ p: 2 }}>
            <Stack spacing={2}>
              <Typography variant="h6">{t('Suggest a family member')}</Typography>
              <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' }, gap: 2 }}>
                <TextField label={t('First name')} value={draft.firstName} onChange={e => setDraft(v => ({ ...v, firstName: e.target.value }))} required />
                <TextField label={t('Middle name')} value={draft.middleName ?? ''} onChange={e => setDraft(v => ({ ...v, middleName: e.target.value }))} />
                <TextField label={t('Last name')} value={draft.lastName} onChange={e => setDraft(v => ({ ...v, lastName: e.target.value }))} required />
                <TextField select label={t('Gender')} value={draft.gender} onChange={e => setDraft(v => ({ ...v, gender: Number(e.target.value) }))}>
                  <MenuItem value={0}>{t('Unknown')}</MenuItem><MenuItem value={1}>{t('Male')}</MenuItem>
                  <MenuItem value={2}>{t('Female')}</MenuItem><MenuItem value={3}>{t('Other')}</MenuItem>
                </TextField>
                <TextField type="date" label={t('Date of birth (optional)')} value={draft.dateOfBirth ?? ''} onChange={e => setDraft(v => ({ ...v, dateOfBirth: e.target.value || null }))} InputLabelProps={{ shrink: true }} />
                <TextField label={t('Notes (optional)')} value={draft.notes ?? ''} onChange={e => setDraft(v => ({ ...v, notes: e.target.value }))} />
              </Box>
              <Button variant="contained" onClick={() => void submit()} disabled={busy || !draft.firstName.trim() || !draft.lastName.trim()}>{t('Submit for approval')}</Button>
            </Stack>
          </Paper>
          <Stack direction="row" justifyContent="space-between" alignItems="center">
            <Typography variant="h6">{t('Contribution requests')}</Typography>
            <Chip size="small" label={items.length} />
          </Stack>
          {items.length === 0 && <Alert severity="info">{t('No contribution requests found.')}</Alert>}
          {items.map(item => {
            let proposal: Proposal;
            try { proposal = JSON.parse(item.proposedData) as Proposal; }
            catch { proposal = { firstName: t('Invalid proposal'), lastName: '', gender: 0 }; }
            return <Paper key={item.id} variant="outlined" sx={{ p: 2 }}>
              <Stack spacing={1}>
                <Stack direction="row" spacing={1} alignItems="center">
                  <Typography fontWeight={700}>{[proposal.firstName, proposal.middleName, proposal.lastName].filter(Boolean).join(' ')}</Typography>
                  <Chip size="small" color={item.status === 1 ? 'warning' : item.status === 2 ? 'success' : 'default'} label={t(statusLabels[item.status] ?? 'Unknown')} />
                </Stack>
                <Typography variant="body2" color="text.secondary">
                  {t('Submitted')}: {new Date(item.submittedAt).toLocaleString()} · {t('Gender')}: {t(['Unknown', 'Male', 'Female', 'Other'][proposal.gender] ?? 'Unknown')}
                  {proposal.dateOfBirth ? ` · ${t('Born')}: ${new Date(proposal.dateOfBirth).toLocaleDateString()}` : ''}
                </Typography>
                {proposal.notes && <Typography variant="body2">{proposal.notes}</Typography>}
                {item.reviewNote && <Typography variant="body2" color="text.secondary">{t('Review note')}: {item.reviewNote}</Typography>}
                {canReview && item.status === 1 && <Stack direction="row" spacing={1}>
                  <Button size="small" variant="contained" onClick={() => void review(item, true)} disabled={busy}>{t('Approve')}</Button>
                  <Button size="small" color="error" variant="outlined" onClick={() => void review(item, false)} disabled={busy}>{t('Reject')}</Button>
                </Stack>}
              </Stack>
            </Paper>;
          })}
        </>}
        {message && <Alert severity={message.toLowerCase().includes('unable') ? 'error' : 'success'}>{message}</Alert>}
      </Stack>
    </PageCard>
  );
}
