import { Alert, Accordion, AccordionDetails, AccordionSummary, Autocomplete, Chip, Paper, Stack, Typography } from '@mui/material';
import ExpandMoreRounded from '@mui/icons-material/ExpandMoreRounded';
import { useEffect, useState } from 'react';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient } from '../services/apiClient';

type FamilyOption = { id: string; familyName: string };
type AuditEntry = {
  id: string; action: number; entityName: string; entityId: string; changeDate: string;
  oldValues?: string | null; newValues?: string | null; userEmail?: string | null;
};
const actions: Record<number, string> = { 1: 'Created', 2: 'Updated', 3: 'Deleted', 4: 'Restored', 5: 'Exported', 6: 'Imported' };

export default function FamilyAuditHistoryPage() {
  const { t } = useLanguage();
  const [families, setFamilies] = useState<FamilyOption[]>([]);
  const [family, setFamily] = useState<FamilyOption | null>(null);
  const [entries, setEntries] = useState<AuditEntry[]>([]);
  const [message, setMessage] = useState('');

  useEffect(() => {
    apiClient.get<FamilyOption[]>('/Families', { params: { pageNumber: 1, pageSize: 500 } })
      .then(response => setFamilies(response.data ?? []))
      .catch(() => setMessage(t('Unable to load families.')));
  }, []);

  const load = async (selected: FamilyOption | null) => {
    setFamily(selected); setEntries([]); setMessage('');
    if (!selected) return;
    try {
      const response = await apiClient.get<AuditEntry[]>(`/AuditLogs/family/${selected.id}`, { params: { pageNumber: 1, pageSize: 100 } });
      setEntries(response.data ?? []);
    } catch (error: any) {
      setMessage(error?.response?.status === 403
        ? t('Only family owners and admins can view audit history.')
        : t('Unable to load family audit history. Check your permissions.'));
    }
  };

  const pretty = (value?: string | null) => {
    if (!value) return t('No recorded values');
    try { return JSON.stringify(JSON.parse(value), null, 2); }
    catch { return value; }
  };

  return (
    <PageCard title={t('Family change history and audit logs')}>
      <Stack spacing={2}>
        <Typography color="text.secondary">{t('Review who changed family records and when. Detailed before-and-after values are visible only to family owners and admins.')}</Typography>
        <Autocomplete options={families} value={family} onChange={(_, value) => void load(value)}
          getOptionLabel={option => option.familyName} isOptionEqualToValue={(option, value) => option.id === value.id}
          renderInput={params => <TextFieldShim {...params} label={t('Family')} />} />
        {message && <Alert severity="error">{message}</Alert>}
        {family && entries.length === 0 && !message && <Alert severity="info">{t('No audit entries were found for this family.')}</Alert>}
        {entries.map(entry => <Paper key={entry.id} variant="outlined" sx={{ p: 1.5 }}>
          <Stack direction={{ xs: 'column', sm: 'row' }} justifyContent="space-between" spacing={1}>
            <Stack spacing={0.5}>
              <Typography fontWeight={700}>{entry.entityName} · {entry.entityId}</Typography>
              <Typography variant="body2" color="text.secondary">{entry.userEmail ?? t('System')} · {new Date(entry.changeDate).toLocaleString()}</Typography>
            </Stack>
            <Chip size="small" label={t(actions[entry.action] ?? 'Changed')} />
          </Stack>
          <Accordion disableGutters elevation={0} sx={{ mt: 1 }}>
            <AccordionSummary expandIcon={<ExpandMoreRounded />}><Typography variant="body2">{t('View change details')}</Typography></AccordionSummary>
            <AccordionDetails>
              <Typography variant="caption" fontWeight={700}>{t('Before')}</Typography>
              <Paper variant="outlined" sx={{ p: 1, mt: 0.5, mb: 1, maxHeight: 220, overflow: 'auto' }}>
                <pre style={{ margin: 0, whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{pretty(entry.oldValues)}</pre>
              </Paper>
              <Typography variant="caption" fontWeight={700}>{t('After')}</Typography>
              <Paper variant="outlined" sx={{ p: 1, mt: 0.5, maxHeight: 220, overflow: 'auto' }}>
                <pre style={{ margin: 0, whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' }}>{pretty(entry.newValues)}</pre>
              </Paper>
            </AccordionDetails>
          </Accordion>
        </Paper>)}
      </Stack>
    </PageCard>
  );
}

function TextFieldShim(props: any) {
  return <input {...props} />;
}
