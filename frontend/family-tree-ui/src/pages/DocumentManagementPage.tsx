import {
  Alert, Box, Button, CircularProgress, Dialog, DialogActions, DialogContent,
  DialogTitle, MenuItem, Stack, TextField, Typography
} from '@mui/material';
import { useEffect, useState } from 'react';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient, getApiErrorMessage } from '../services/apiClient';

type PersonOption = { id: string; firstName: string; lastName: string };
type FamilyDocument = {
  id: string;
  personId: string;
  documentName: string;
  documentType: string;
  category: string;
  contentType?: string;
  description?: string | null;
  accessLevel: number;
  uploadedDate: string;
  fileSizeBytes: number;
  versionNumber: number;
  isCurrent: boolean;
};

const MAX_FILE_SIZE = 20 * 1024 * 1024;
const ACCEPTED_FILE_TYPES = '.pdf,.png,.jpg,.jpeg,.webp,.txt,.doc,.docx,.xls,.xlsx';

export default function DocumentManagementPage() {
  const { t } = useLanguage();
  const [persons, setPersons] = useState<PersonOption[]>([]);
  const [personId, setPersonId] = useState('');
  const [documents, setDocuments] = useState<FamilyDocument[]>([]);
  const [file, setFile] = useState<File | null>(null);
  const [documentName, setDocumentName] = useState('');
  const [description, setDescription] = useState('');
  const [category, setCategory] = useState('Birth Certificate');
  const [customCategory, setCustomCategory] = useState('');
  const [accessLevel, setAccessLevel] = useState(1);
  const [versionOfDocumentId, setVersionOfDocumentId] = useState('');
  const [search, setSearch] = useState('');
  const [message, setMessage] = useState('');
  const [messageSeverity, setMessageSeverity] = useState<'success' | 'error' | 'info'>('info');
  const [isLoadingPersons, setIsLoadingPersons] = useState(true);
  const [isLoadingDocuments, setIsLoadingDocuments] = useState(false);
  const [isUploading, setIsUploading] = useState(false);
  const [editing, setEditing] = useState<FamilyDocument | null>(null);
  const [editName, setEditName] = useState('');
  const [editDescription, setEditDescription] = useState('');
  const [editCategory, setEditCategory] = useState('Other');
  const [editCustomCategory, setEditCustomCategory] = useState('');
  const [editAccessLevel, setEditAccessLevel] = useState(1);

  const notify = (text: string, severity: 'success' | 'error' | 'info' = 'info') => {
    setMessage(text);
    setMessageSeverity(severity);
  };

  useEffect(() => {
    setIsLoadingPersons(true);
    apiClient.get<PersonOption[]>('/Persons', { params: { pageNumber: 1, pageSize: 500 } })
      .then((response) => {
        setPersons(response.data);
        if (response.data.length > 0) setPersonId(response.data[0].id);
      })
      .catch((error) => notify(getApiErrorMessage(error), 'error'))
      .finally(() => setIsLoadingPersons(false));
  }, []);

  const loadDocuments = async () => {
    if (!personId) { setDocuments([]); return; }
    setIsLoadingDocuments(true);
    try {
      const response = await apiClient.get<FamilyDocument[]>(`/Documents/person/${personId}`);
      setDocuments(response.data);
    } catch (error) {
      notify(getApiErrorMessage(error), 'error');
    } finally {
      setIsLoadingDocuments(false);
    }
  };

  useEffect(() => { void loadDocuments(); }, [personId]);

  const upload = async () => {
    if (!personId || !file) { notify(t('Select a person and file.'), 'error'); return; }
    if (file.size > MAX_FILE_SIZE) { notify(t('Files must be 20 MB or smaller.'), 'error'); return; }
    const form = new FormData();
    form.append('PersonId', personId);
    form.append('DocumentName', documentName.trim() || file.name);
    form.append('Description', description);
    form.append('Category', category === 'Other' ? (customCategory.trim() || 'Other') : category);
    form.append('AccessLevel', String(accessLevel));
    if (versionOfDocumentId) form.append('VersionOfDocumentId', versionOfDocumentId);
    form.append('file', file);
    setIsUploading(true);
    try {
      await apiClient.post('/Documents/upload', form);
      setFile(null);
      setDocumentName('');
      setDescription('');
      setCategory('Birth Certificate');
      setCustomCategory('');
      setVersionOfDocumentId('');
      notify(t('Document uploaded.'), 'success');
      await loadDocuments();
    } catch (error) {
      notify(getApiErrorMessage(error), 'error');
    } finally {
      setIsUploading(false);
    }
  };

  const getFileBlob = async (id: string) => {
    const response = await apiClient.get(`/Documents/${id}/preview`, { responseType: 'blob' });
    return URL.createObjectURL(response.data);
  };

  const preview = async (document: FamilyDocument) => {
    try {
      const url = await getFileBlob(document.id);
      const opened = window.open(url, '_blank', 'noopener,noreferrer');
      if (!opened) {
        const link = window.document.createElement('a');
        link.href = url;
        link.target = '_blank';
        link.rel = 'noopener noreferrer';
        link.click();
      }
      window.setTimeout(() => URL.revokeObjectURL(url), 60_000);
    } catch (error) {
      notify(getApiErrorMessage(error), 'error');
    }
  };

  const download = async (document: FamilyDocument) => {
    try {
      const response = await apiClient.get(`/Documents/${document.id}/download`, { responseType: 'blob' });
      const url = URL.createObjectURL(response.data);
      const link = window.document.createElement('a');
      link.href = url;
      link.download = document.documentName || 'family-document';
      link.click();
      window.setTimeout(() => URL.revokeObjectURL(url), 10_000);
    } catch (error) {
      notify(getApiErrorMessage(error), 'error');
    }
  };

  const openEdit = (document: FamilyDocument) => {
    setEditing(document);
    setEditName(document.documentName);
    setEditDescription(document.description ?? '');
    const standardCategories = ['Birth Certificate', 'ID Proof', 'Education', 'Marriage Record', 'Death Certificate', 'Medical Record', 'Property Record', 'Other'];
    setEditCategory(standardCategories.includes(document.category) ? document.category : 'Other');
    setEditCustomCategory(standardCategories.includes(document.category) ? '' : document.category);
    setEditAccessLevel(document.accessLevel);
  };

  const saveEdit = async () => {
    if (!editing || !editName.trim()) return;
    try {
      await apiClient.put(`/Documents/${editing.id}`, {
        documentName: editName.trim(),
        documentType: editing.documentType,
        description: editDescription,
        category: editCategory === 'Other' ? (editCustomCategory.trim() || 'Other') : editCategory,
        accessLevel: editAccessLevel
      });
      setEditing(null);
      notify(t('Document updated.'), 'success');
      await loadDocuments();
    } catch (error) {
      notify(getApiErrorMessage(error), 'error');
    }
  };

  const remove = async (document: FamilyDocument) => {
    if (!window.confirm(t('Delete this document?'))) return;
    try {
      await apiClient.delete(`/Documents/${document.id}`);
      notify(t('Document deleted.'), 'success');
      await loadDocuments();
    } catch (error) {
      notify(getApiErrorMessage(error), 'error');
    }
  };

  const visibleDocuments = documents.filter((document) =>
    document.documentName.toLowerCase().includes(search.toLowerCase()) ||
    (document.description ?? '').toLowerCase().includes(search.toLowerCase()) ||
    document.documentType.toLowerCase().includes(search.toLowerCase()) ||
    (document.category ?? '').toLowerCase().includes(search.toLowerCase())
  );

  const formatSize = (bytes: number) => bytes < 1024 * 1024
    ? `${Math.max(1, Math.ceil(bytes / 1024))} KB`
    : `${(bytes / (1024 * 1024)).toFixed(1)} MB`;

  return (
    <PageCard title={t('Document Management')}>
      <Stack spacing={2.5}>
        <TextField select label={t('Person')} value={personId} onChange={(event) => setPersonId(event.target.value)} fullWidth disabled={isLoadingPersons}>
          {persons.map((person) => <MenuItem key={person.id} value={person.id}>{person.firstName} {person.lastName}</MenuItem>)}
        </TextField>

        <Box sx={{ p: 2, border: '1px solid', borderColor: 'divider', borderRadius: 2 }}>
          <Typography variant="h6" gutterBottom>{t('Add a family document')}</Typography>
          <Stack spacing={2}>
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
              <Button component="label" variant="outlined">
                {file ? file.name : t('Choose document')}
                <input hidden type="file" accept={ACCEPTED_FILE_TYPES} onChange={(event) => setFile(event.target.files?.[0] ?? null)} />
              </Button>
              <TextField label={t('Document name')} value={documentName} onChange={(event) => setDocumentName(event.target.value)} fullWidth />
            </Stack>
            {file && <Typography variant="caption" color="text.secondary">{formatSize(file.size)} · {file.type || t('Unknown file type')} · {t('Maximum file size: 20 MB')}</Typography>}
            <TextField select label={t('Document category')} value={category} onChange={(event) => setCategory(event.target.value)} fullWidth>
              {['Birth Certificate', 'ID Proof', 'Education', 'Marriage Record', 'Death Certificate', 'Medical Record', 'Property Record', 'Other'].map((value) => <MenuItem key={value} value={value}>{t(value)}</MenuItem>)}
            </TextField>
            {category === 'Other' && <TextField label={t('Custom category')} value={customCategory} onChange={(event) => setCustomCategory(event.target.value)} fullWidth />}
            <TextField label={t('Description')} value={description} onChange={(event) => setDescription(event.target.value)} multiline minRows={2} />
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
              <TextField select label={t('Who can access this document?')} value={accessLevel} onChange={(event) => setAccessLevel(Number(event.target.value))} fullWidth>
                <MenuItem value={1}>{t('Family members')}</MenuItem>
                <MenuItem value={2}>{t('Editors and admins')}</MenuItem>
                <MenuItem value={3}>{t('Family admins only')}</MenuItem>
              </TextField>
              <TextField select label={t('Upload as a version')} value={versionOfDocumentId} onChange={(event) => setVersionOfDocumentId(event.target.value)} fullWidth>
                <MenuItem value="">{t('New document')}</MenuItem>
                {documents.filter((item) => item.isCurrent).map((item) => <MenuItem key={item.id} value={item.id}>{item.documentName}</MenuItem>)}
              </TextField>
            </Stack>
            <Box><Button variant="contained" disabled={isUploading || !file || !personId} onClick={() => void upload()}>{isUploading ? t('Uploading…') : t('Upload document')}</Button></Box>
          </Stack>
        </Box>

        <Stack direction={{ xs: 'column', sm: 'row' }} alignItems={{ sm: 'center' }} justifyContent="space-between" spacing={1}>
          <Typography variant="h6">{t('Stored documents')} ({documents.length})</Typography>
          <TextField size="small" label={t('Search documents')} value={search} onChange={(event) => setSearch(event.target.value)} sx={{ minWidth: { sm: 260 } }} />
        </Stack>

        {message && <Alert severity={messageSeverity} onClose={() => setMessage('')}>{message}</Alert>}
        {isLoadingDocuments && <Stack alignItems="center" py={3}><CircularProgress /></Stack>}
        {!isLoadingDocuments && visibleDocuments.length === 0 && (
          <Typography color="text.secondary" sx={{ py: 2 }}>{documents.length ? t('No matching documents.') : t('No documents have been added for this person yet.')}</Typography>
        )}
        {visibleDocuments.map((document) => (
          <Stack key={document.id} direction={{ xs: 'column', md: 'row' }} spacing={2} alignItems={{ md: 'center' }} sx={{ p: 2, border: '1px solid', borderColor: 'divider', borderRadius: 2 }}>
            <Stack sx={{ flex: 1, minWidth: 0 }} spacing={0.5}>
              <Typography fontWeight={600}>{document.documentName} · v{document.versionNumber}{document.isCurrent ? '' : ` · ${t('Previous version')}`}</Typography>
              <Typography variant="body2" color="text.secondary">{t(document.category)} · {document.documentType} · {formatSize(document.fileSizeBytes)} · {new Date(document.uploadedDate).toLocaleDateString()}</Typography>
              {document.description && <Typography variant="body2">{document.description}</Typography>}
              <Typography variant="caption" color="text.secondary">{document.accessLevel === 1 ? t('Family members') : document.accessLevel === 2 ? t('Editors and admins') : t('Family admins only')}</Typography>
            </Stack>
            <Stack direction="row" spacing={1} flexWrap="wrap">
              <Button size="small" variant="outlined" onClick={() => void preview(document)}>{t('Preview')}</Button>
              <Button size="small" variant="outlined" onClick={() => void download(document)}>{t('Download')}</Button>
              <Button size="small" onClick={() => openEdit(document)}>{t('Edit')}</Button>
              <Button size="small" color="error" onClick={() => void remove(document)}>{t('Delete')}</Button>
            </Stack>
          </Stack>
        ))}
      </Stack>

      <Dialog open={Boolean(editing)} onClose={() => setEditing(null)} fullWidth maxWidth="sm">
        <DialogTitle>{t('Edit document details')}</DialogTitle>
        <DialogContent>
          <Stack spacing={2} sx={{ pt: 1 }}>
            <TextField label={t('Document name')} value={editName} onChange={(event) => setEditName(event.target.value)} fullWidth />
            <TextField select label={t('Document category')} value={editCategory} onChange={(event) => setEditCategory(event.target.value)} fullWidth>
              {['Birth Certificate', 'ID Proof', 'Education', 'Marriage Record', 'Death Certificate', 'Medical Record', 'Property Record', 'Other'].map((value) => <MenuItem key={value} value={value}>{t(value)}</MenuItem>)}
            </TextField>
            {editCategory === 'Other' && <TextField label={t('Custom category')} value={editCustomCategory} onChange={(event) => setEditCustomCategory(event.target.value)} fullWidth />}
            <TextField label={t('Description')} value={editDescription} onChange={(event) => setEditDescription(event.target.value)} multiline minRows={2} fullWidth />
            <TextField select label={t('Who can access this document?')} value={editAccessLevel} onChange={(event) => setEditAccessLevel(Number(event.target.value))} fullWidth>
              <MenuItem value={1}>{t('Family members')}</MenuItem>
              <MenuItem value={2}>{t('Editors and admins')}</MenuItem>
              <MenuItem value={3}>{t('Family admins only')}</MenuItem>
            </TextField>
          </Stack>
        </DialogContent>
        <DialogActions>
          <Button onClick={() => setEditing(null)}>{t('Cancel')}</Button>
          <Button variant="contained" onClick={() => void saveEdit()} disabled={!editName.trim()}>{t('Save')}</Button>
        </DialogActions>
      </Dialog>
    </PageCard>
  );
}
