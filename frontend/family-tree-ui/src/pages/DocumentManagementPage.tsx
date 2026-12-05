import { Alert, Box, Button, CircularProgress, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient, getApiErrorMessage } from '../services/apiClient';

type PersonOption = { id: string; firstName: string; lastName: string };
type Document = { id: string; personId: string; documentName: string; documentType: string; uploadedDate: string; fileSizeBytes: number; versionNumber: number };

export default function DocumentManagementPage() {
  const { t } = useLanguage();
  const [persons, setPersons] = useState<PersonOption[]>([]);
  const [personId, setPersonId] = useState('');
  const [documents, setDocuments] = useState<Document[]>([]);
  const [file, setFile] = useState<File | null>(null);
  const [documentName, setDocumentName] = useState('');
  const [description, setDescription] = useState('');
  const [message, setMessage] = useState('');
  const [isLoadingPersons, setIsLoadingPersons] = useState(true);
  const [isLoadingDocuments, setIsLoadingDocuments] = useState(false);

  useEffect(() => {
    setIsLoadingPersons(true);
    apiClient.get<PersonOption[]>('/Persons', { params: { pageNumber: 1, pageSize: 500 } })
      .then((response) => {
        setPersons(response.data);
        if (response.data.length > 0) setPersonId(response.data[0].id);
      })
      .catch((error) => setMessage(getApiErrorMessage(error)))
      .finally(() => setIsLoadingPersons(false));
  }, []);

  const loadDocuments = async () => {
    if (!personId) { setMessage(t("Select a person.")); return; }
    setIsLoadingDocuments(true);
    try {
      const response = await apiClient.get<Document[]>(`/Documents/person/${personId}`);
      setDocuments(response.data);
      setMessage('');
    } catch (error) { setMessage(getApiErrorMessage(error)); }
    finally { setIsLoadingDocuments(false); }
  };

  useEffect(() => { if (personId) void loadDocuments(); }, [personId]);

  const upload = async () => {
    if (!personId || !file) { setMessage(t("Select a person and file.")); return; }
    const form = new FormData();
    form.append('PersonId', personId);
    form.append('DocumentName', documentName);
    form.append('Description', description);
    form.append('file', file);
    try {
      await apiClient.post('/Documents/upload', form);
      setFile(null);
      setDocumentName('');
      setDescription('');
      await loadDocuments();
      setMessage(t("Document uploaded."));
    } catch (error) { setMessage(getApiErrorMessage(error)); }
  };

  const download = async (id: string) => {
    try {
      const foundDocument = documents.find((item) => item.id === id);
      const response = await apiClient.get(`/Documents/${id}/download`, { responseType: 'blob' });
      const url = URL.createObjectURL(response.data);
      const link = window.document.createElement('a');
      link.href = url;
      link.download = foundDocument?.documentName || 'family-document';
      link.click();
      URL.revokeObjectURL(url);
    } catch (error) {
      setMessage(getApiErrorMessage(error));
    }
  };

  return (
    <PageCard title={t("Document Management")}>
      <Stack spacing={2}>
        <TextField select label={t("Person")} value={personId} onChange={(event) => setPersonId(event.target.value)} fullWidth disabled={isLoadingPersons}>
          {persons.map((person) => <MenuItem key={person.id} value={person.id}>{person.firstName} {person.lastName}</MenuItem>)}
        </TextField>
        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
          <Button component="label" variant="outlined">{file ? file.name : 'Choose document'}<input hidden type="file" onChange={(event) => setFile(event.target.files?.[0] ?? null)} /></Button>
          <TextField label={t("Document name")} value={documentName} onChange={(event) => setDocumentName(event.target.value)} fullWidth />
        </Stack>
        <TextField label={t("Description")} value={description} onChange={(event) => setDescription(event.target.value)} multiline minRows={2} />
        <Box><Button variant="contained" onClick={() => void upload()}>{t("Upload")}</Button></Box>
        {message && <Alert severity={message === 'Document uploaded.' ? 'success' : 'error'}>{message}</Alert>}
        {isLoadingDocuments && <Stack alignItems="center" py={3}><CircularProgress /></Stack>}
        {documents.map((document) => (
          <Stack key={document.id} direction={{ xs: 'column', sm: 'row' }} spacing={2} alignItems={{ sm: 'center' }} sx={{ p: 2, border: '1px solid', borderColor: 'divider', borderRadius: 1 }}>
            <Stack sx={{ flex: 1 }}>
              <Typography>{document.documentName} · v{document.versionNumber}</Typography>
              <Typography variant="body2" color="text.secondary">{document.documentType} · {Math.ceil(document.fileSizeBytes / 1024)} KB</Typography>
            </Stack>
            <Button variant="outlined" onClick={() => void download(document.id)}>{t("Download")}</Button>
          </Stack>
        ))}
      </Stack>
    </PageCard>
  );
}
