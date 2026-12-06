import { Autocomplete, Button, MenuItem, Stack, TextField, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient } from '../services/apiClient';

type FamilyOption = {
  id: string;
  familyName: string;
};

type TransferFormat = 'gedcom' | 'csv' | 'json' | 'excel' | 'svg';

const exportFormats: Array<{ value: TransferFormat; label: string }> = [
  { value: 'gedcom', label: 'GEDCOM (.ged)' },
  { value: 'csv', label: 'CSV (.csv)' },
  { value: 'json', label: 'JSON (.json)' },
  { value: 'excel', label: 'Excel workbook (.xlsx)' },
  { value: 'svg', label: 'Family tree image (.svg)' }
];

const importFormats = [
  { value: 'gedcom', label: 'GEDCOM (.ged)' },
  { value: 'csv', label: 'CSV (.csv)' },
  { value: 'json', label: 'JSON (.json)' }
  , { value: 'excel', label: 'Excel workbook (.xlsx)' }
];

const normalizeImportError = (error: any): string => {
  const raw = error?.response?.data?.message ?? error?.response?.data;
  const known = typeof raw === 'string' ? raw : '';
  return known || 'Unable to import this file.';
};

export default function ImportExportPage() {
  const { t } = useLanguage();
  const [families, setFamilies] = useState<FamilyOption[]>([]);
  const [family, setFamily] = useState<FamilyOption | null>(null);
  const [exportFormat, setExportFormat] = useState<TransferFormat>('gedcom');
  const [importFormat, setImportFormat] = useState('gedcom');
  const [file, setFile] = useState<File | null>(null);
  const [backupFile, setBackupFile] = useState<File | null>(null);
  const [message, setMessage] = useState('');
  const [isBusy, setIsBusy] = useState(false);
  const [gedcomValidation, setGedcomValidation] = useState<{ valid: boolean; people: number; relationships: number; marriages: number; errors: string[]; warnings: string[] } | null>(null);

  useEffect(() => {
    const loadFamilies = async () => {
      try {
        const response = await apiClient.get<FamilyOption[]>('/Families', { params: { pageNumber: 1, pageSize: 500 } });
        setFamilies(response.data);
      } catch {
        setMessage(t("Unable to load families. Please refresh and try again."));
      }
    };
    void loadFamilies();
  }, []);

  const exportFamily = async () => {
    if (!family) {
      setMessage(t("Select a family before exporting."));
      return;
    }

    setIsBusy(true);
    setMessage('');
    try {
      const response = await apiClient.get(`/ImportExport/family/${family.id}/export/${exportFormat}`, { responseType: 'blob' });
      const contentDisposition = response.headers['content-disposition'] as string | undefined;
      const filename = contentDisposition?.match(/filename="?([^";]+)"?/i)?.[1] ?? `${family.familyName}.${exportFormat === 'gedcom' ? 'ged' : exportFormat}`;
      const url = URL.createObjectURL(response.data);
      const link = document.createElement('a');
      link.href = url;
      link.download = filename;
      link.click();
      URL.revokeObjectURL(url);
      setMessage(`${exportFormat.toUpperCase()} ${t('export downloaded')}`);
    } catch {
      setMessage(t("Unable to export this family. Please verify your permissions."));
    } finally {
      setIsBusy(false);
    }
  };

  const validateGedcom = async () => {
    if (!family || !file) { setMessage(t("Select a family and an import file.")); return; }
    setIsBusy(true); setMessage(''); setGedcomValidation(null);
    try {
      const formData = new FormData();
      formData.append('file', file);
      const response = await apiClient.post(`/ImportExport/family/${family.id}/import/gedcom/validate`, formData);
      setGedcomValidation(response.data);
      setMessage(response.data.valid ? t("GEDCOM validation passed. You can import this file.") : t("GEDCOM validation found errors. Fix them before importing."));
    } catch (error: any) {
      setMessage(t(normalizeImportError(error)));
    } finally { setIsBusy(false); }
  };

  const importFamily = async () => {
    if (!family || !file) {
      setMessage(t("Select a family and an import file."));
      return;
    }

    setIsBusy(true);
    setMessage('');
    try {
      const formData = new FormData();
      formData.append('file', file);
      const response = await apiClient.post(`/ImportExport/family/${family.id}/import/${importFormat}`, formData);
      setMessage(`${t('Imported')} ${response.data.importedPeople} ${t('people and')} ${response.data.importedRelationships} ${t('relationships')}.`);
      setFile(null);
      setGedcomValidation(null);
    } catch (error: any) {
      setMessage(t(normalizeImportError(error)));
    } finally {
      setIsBusy(false);
    }
  };

  const downloadBackup = async () => {
    if (!family) { setMessage(t("Select a family before exporting.")); return; }
    setIsBusy(true); setMessage('');
    try {
      const response = await apiClient.get(`/ImportExport/family/${family.id}/backup`, { responseType: 'blob' });
      const url = URL.createObjectURL(response.data);
      const link = document.createElement('a');
      link.href = url;
      link.download = `family-backup-${family.id}.zip`;
      link.click();
      URL.revokeObjectURL(url);
      setMessage(t('Verified family archive downloaded.'));
    } catch {
      setMessage(t('Unable to download the family backup. Family administrator access is required.'));
    } finally { setIsBusy(false); }
  };

  const submitBackup = async (restore: boolean) => {
    if (!family || !backupFile) { setMessage(t('Choose a family and backup archive first.')); return; }
    setIsBusy(true); setMessage('');
    try {
      const formData = new FormData();
      formData.append('file', backupFile);
      const action = restore ? 'restore' : 'verify';
      const response = await apiClient.post(`/ImportExport/family/${family.id}/backup/${action}`, formData);
      setMessage(restore
        ? t('Backup verified and family data restored.')
        : t('Backup verification passed. The archive is intact.'));
    } catch (error: any) {
      setMessage(normalizeImportError(error) || t('Backup verification or restore failed.'));
    } finally { setIsBusy(false); }
  };

  const downloadExcelTemplate = async () => {
    try {
      const response = await apiClient.get('/ImportExport/excel-template', { responseType: 'blob' });
      const url = URL.createObjectURL(response.data);
      const link = document.createElement('a');
      link.href = url;
      link.download = 'family-tree-template.xlsx';
      link.click();
      URL.revokeObjectURL(url);
    } catch {
      setMessage(t("Unable to download the Excel template."));
    }
  };

  return (
    <PageCard title={t("Import / Export")}>
      <Stack spacing={3}>
        <Typography color="text.secondary">
          {t('Move a family tree between genealogy systems with GEDCOM, or use CSV and JSON for data exchange.')}
        </Typography>
        <Autocomplete
          options={families}
          value={family}
          onChange={(_, value) => setFamily(value)}
          getOptionLabel={(option) => option.familyName}
          isOptionEqualToValue={(option, value) => option.id === value.id}
          renderInput={(params) => <TextField {...params} label={t("Family")} fullWidth />}
        />
        <Stack spacing={1}>
          <Typography variant="h6">{t("Export family tree")}</Typography>
          <TextField select label={t("Format")} value={exportFormat} onChange={(event) => setExportFormat(event.target.value as TransferFormat)} fullWidth>
            {exportFormats.map((format) => <MenuItem key={format.value} value={format.value}>{t(format.label)}</MenuItem>)}
          </TextField>
          <Button variant="contained" onClick={() => void exportFamily()} disabled={isBusy}>{t("Download export")}</Button>
        </Stack>
        <Stack spacing={1}>
          <Typography variant="h6">{t("Family backup and recovery")}</Typography>
          <Typography color="text.secondary">{t("Download a family archive with an integrity manifest, verify an existing archive, or restore its family records. Restore adds the archived records to the selected family.")}</Typography>
          <Button variant="contained" onClick={() => void downloadBackup()} disabled={isBusy || !family}>{t("Download family backup")}</Button>
          <Button component="label" variant="outlined" disabled={isBusy}>
            {backupFile ? backupFile.name : t("Choose backup archive")}
            <input hidden type="file" accept=".zip,application/zip" onChange={(event) => setBackupFile(event.target.files?.[0] ?? null)} />
          </Button>
          <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
            <Button variant="outlined" onClick={() => void submitBackup(false)} disabled={isBusy || !backupFile || !family}>{t("Verify backup")}</Button>
            <Button variant="contained" color="warning" onClick={() => void submitBackup(true)} disabled={isBusy || !backupFile || !family}>{t("Restore family data")}</Button>
          </Stack>
        </Stack>
        <Stack spacing={1}>
          <Typography variant="h6">{t("Import into family tree")}</Typography>
          <Button variant="text" onClick={() => void downloadExcelTemplate()} disabled={isBusy}>{t("Download Excel sample template")}</Button>
          <TextField select label={t("Format")} value={importFormat} onChange={(event) => setImportFormat(event.target.value)} fullWidth>
            {importFormats.map((format) => <MenuItem key={format.value} value={format.value}>{format.label}</MenuItem>)}
          </TextField>
          <Button component="label" variant="outlined" disabled={isBusy}>
            {file ? file.name : t('Choose import file')}
            <input hidden type="file" accept={importFormat === 'gedcom' ? '.ged,.gedcom' : importFormat === 'excel' ? '.xlsx' : `.${importFormat}`} onChange={(event) => { setFile(event.target.files?.[0] ?? null); setGedcomValidation(null); }} />
          </Button>
          {importFormat === 'gedcom' && (
            <Button variant="outlined" onClick={() => void validateGedcom()} disabled={isBusy || !file || !family}>{t("Validate GEDCOM relationships")}</Button>
          )}
          {gedcomValidation && (
            <Stack spacing={0.5}>
              <Typography color={gedcomValidation.valid ? 'success.main' : 'error.main'}>
                {gedcomValidation.people} people · {gedcomValidation.relationships} relationships · {gedcomValidation.marriages} marriages
              </Typography>
              {gedcomValidation.errors.map((item, index) => <Typography key={`error-${index}`} color="error" variant="body2">{item}</Typography>)}
              {gedcomValidation.warnings.map((item, index) => <Typography key={`warning-${index}`} color="warning.main" variant="body2">{item}</Typography>)}
            </Stack>
          )}
          <Button variant="contained" color="success" onClick={() => void importFamily()} disabled={isBusy || (importFormat === 'gedcom' && gedcomValidation?.valid === false)}>{t("Import file")}</Button>
        </Stack>
        {message && <Typography color={message.toLowerCase().includes('unable') ? 'error' : 'success'}>{message}</Typography>}
      </Stack>
    </PageCard>
  );
}
