import { Autocomplete, Avatar, Button, FormControlLabel, Grid2, MenuItem, Stack, Switch, TextField, Typography } from '@mui/material';
import { useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import PageCard from '../components/PageCard';
import { useLanguage } from '../i18n';
import { apiClient } from '../services/apiClient';

type FamilyOption = {
  id: string;
  familyName: string;
};

type PersonOption = {
  id: string;
  firstName: string;
  middleName?: string;
  lastName: string;
  gender?: number;
  dateOfBirth?: string;
  dateOfBirthPrecision?: number;
  age?: number;
  placeOfBirth?: string;
  dateOfDeath?: string;
  dateOfDeathPrecision?: number;
  isDeceased?: boolean;
  placeOfDeath?: string;
  biography?: string;
  occupation?: string;
  education?: string;
  notes?: string;
  isLiving?: boolean;
  email?: string;
  phone?: string;
  profileImage?: string;
  visibility?: number;
  hideDateOfBirth?: boolean;
  hidePhone?: boolean;
  hideEmail?: boolean;
  hideAddress?: boolean;
  hideDocuments?: boolean;
  hideProfile?: boolean;
};

export default function PersonManagementPage() {
  const { t } = useLanguage();
  const [searchParams] = useSearchParams();
  const requestedFamilyId = searchParams.get('familyId');
  const requestedPersonId = searchParams.get('personId');
  const [families, setFamilies] = useState<FamilyOption[]>([]);
  const [selectedFamily, setSelectedFamily] = useState<FamilyOption | null>(null);
  const [persons, setPersons] = useState<PersonOption[]>([]);
  const [selectedPerson, setSelectedPerson] = useState<PersonOption | null>(null);
  const [form, setForm] = useState({
    firstName: '',
    middleName: '',
    lastName: '',
    gender: 1,
    isAlive: true,
    isDeceased: false,
    dateOfBirth: '',
    dateOfBirthPrecision: 0,
    placeOfBirth: '',
    dateOfDeath: '',
    dateOfDeathPrecision: 0,
    placeOfDeath: '',
    biography: '',
    occupation: '',
    education: '',
    notes: '',
    email: '',
    phone: '',
    profileImage: '',
    visibility: 2,
    hideDateOfBirth: false,
    hidePhone: false,
    hideEmail: false,
    hideAddress: false,
    hideDocuments: false,
    hideProfile: false
  });
  const [imagePreview, setImagePreview] = useState<string>('');
  const [message, setMessage] = useState('');
  const [isUpdating, setIsUpdating] = useState(false);

  const calculateAgeFromDob = (dateOfBirth?: string) => {
    if (!dateOfBirth) return '';

    const dob = new Date(dateOfBirth);
    const today = new Date();
    if (Number.isNaN(dob.getTime())) return '';

    let age = today.getFullYear() - dob.getFullYear();
    const monthDiff = today.getMonth() - dob.getMonth();
    const dayDiff = today.getDate() - dob.getDate();

    if (monthDiff < 0 || (monthDiff === 0 && dayDiff < 0)) {
      age -= 1;
    }

    return age >= 0 ? String(age) : '';
  };

  const toUtcDate = (date: string) => date ? `${date}T00:00:00.000Z` : undefined;

  useEffect(() => {
    const loadFamilies = async () => {
      try {
        const response = await apiClient.get<FamilyOption[]>('/Families', {
          params: { pageNumber: 1, pageSize: 200 }
        });
        setFamilies(response.data);
      } catch {
        setMessage(t("Unable to load families. Please refresh and try again."));
      }
    };

    loadFamilies();
  }, []);

  const loadPersons = async (familyId: string) => {
    try {
      const response = await apiClient.get<PersonOption[]>('/Persons', {
        params: { pageNumber: 1, pageSize: 500, familyId }
      });
      setPersons(response.data);
    } catch {
      setMessage(t("Unable to load persons."));
    }
  };

  const handleSelectPerson = (person: PersonOption | null) => {
    setSelectedPerson(person);
    if (person) {
      setForm({
        firstName: person.firstName,
        middleName: person.middleName || '',
        lastName: person.lastName,
        gender: person.gender ?? 0,
        isAlive: true,
        isDeceased: person.isDeceased || false,
        dateOfBirth: person.dateOfBirth ? person.dateOfBirth.split('T')[0] : '',
        dateOfBirthPrecision: person.dateOfBirthPrecision ?? 0,
        placeOfBirth: person.placeOfBirth || '',
        dateOfDeath: person.dateOfDeath ? person.dateOfDeath.split('T')[0] : '',
        dateOfDeathPrecision: person.dateOfDeathPrecision ?? 0,
        placeOfDeath: person.placeOfDeath || '',
        biography: person.biography || '',
        occupation: person.occupation || '',
        education: person.education || '',
        notes: person.notes || '',
        email: person.email || '',
        phone: person.phone || '',
        profileImage: person.profileImage || '',
        visibility: person.visibility || 2,
        hideDateOfBirth: person.hideDateOfBirth || false,
        hidePhone: person.hidePhone || false,
        hideEmail: person.hideEmail || false,
        hideAddress: person.hideAddress || false,
        hideDocuments: person.hideDocuments || false,
        hideProfile: person.hideProfile || false
      });
      setImagePreview(person.profileImage || '');
      setIsUpdating(true);
    }
  };

  useEffect(() => {
    if (!requestedFamilyId || selectedFamily || families.length === 0) return;
    const family = families.find((option) => option.id === requestedFamilyId);
    if (family) {
      setSelectedFamily(family);
      void loadPersons(family.id);
    }
  }, [families, requestedFamilyId, selectedFamily]);

  useEffect(() => {
    if (!requestedPersonId || !requestedFamilyId || !selectedFamily || selectedFamily.id !== requestedFamilyId || isUpdating) return;
    const person = persons.find((option) => option.id === requestedPersonId);
    if (person) handleSelectPerson(person);
  }, [isUpdating, persons, requestedFamilyId, requestedPersonId, selectedFamily]);

  const handleSelectFamily = (family: FamilyOption | null) => {
    setSelectedFamily(family);
    if (!isUpdating) setSelectedPerson(null);
    setPersons([]);
    if (family) {
      loadPersons(family.id);
    }
    if (!isUpdating) {
      setForm({
        firstName: '',
        middleName: '',
        lastName: '',
        gender: 1,
        isAlive: true,
        isDeceased: false,
        dateOfBirth: '',
        dateOfBirthPrecision: 0,
        placeOfBirth: '',
        dateOfDeath: '',
        dateOfDeathPrecision: 0,
        placeOfDeath: '',
        biography: '',
        occupation: '',
        education: '',
        notes: '',
        email: '',
        phone: '',
        profileImage: '',
        visibility: 2,
        hideDateOfBirth: false,
        hidePhone: false,
        hideEmail: false,
        hideAddress: false,
        hideDocuments: false,
        hideProfile: false
      });
      setImagePreview('');
    }
  };

  const handleImageSelect = (event: React.ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0];
    if (file) {
      const reader = new FileReader();
      reader.onload = (e) => {
        const dataUrl = e.target?.result as string;
        setImagePreview(dataUrl);
        setForm({ ...form, profileImage: dataUrl });
      };
      reader.readAsDataURL(file);
    }
  };

  const confirmLifecycleWarnings = async (personId?: string) => {
    if (!selectedFamily) return null;
    const response = await apiClient.get<{
      possibleDuplicateCount: number;
      warnings: string[];
    }>('/Persons/lifecycle-check', {
      params: {
        familyId: selectedFamily.id,
        personId,
        firstName: form.firstName,
        lastName: form.lastName,
        dateOfBirth: toUtcDate(form.dateOfBirth),
        dateOfBirthPrecision: form.dateOfBirthPrecision,
        dateOfDeath: toUtcDate(form.dateOfDeath),
        dateOfDeathPrecision: form.dateOfDeathPrecision,
        isDeceased: form.isDeceased
      }
    });

    const warnings = [...response.data.warnings];
    if (response.data.possibleDuplicateCount > 0) {
      warnings.push(`A possible duplicate exists in this family (${response.data.possibleDuplicateCount} match(es)).`);
    }

    if (warnings.length > 0 && !window.confirm(`${warnings.join('\n')}\n\nContinue?`))
      return null;

    return { confirmPossibleDuplicate: response.data.possibleDuplicateCount > 0 };
  };

  const createPerson = async () => {
    if (!selectedFamily) {
      setMessage(t("Please select a family."));
      return;
    }

    try {
      const lifecycleCheck = await confirmLifecycleWarnings();
      if (!lifecycleCheck) return;
      const response = await apiClient.post('/Persons', {
        familyId: selectedFamily.id,
        firstName: form.firstName,
        middleName: form.middleName || null,
        lastName: form.lastName,
        gender: form.gender,
        isAlive: form.isAlive,
        isDeceased: form.isDeceased,
        dateOfBirth: toUtcDate(form.dateOfBirth) ?? null,
        dateOfBirthPrecision: form.dateOfBirthPrecision,
        placeOfBirth: form.placeOfBirth || null,
        dateOfDeath: toUtcDate(form.dateOfDeath) ?? null,
        dateOfDeathPrecision: form.dateOfDeathPrecision,
        placeOfDeath: form.placeOfDeath || null,
        biography: form.biography || null,
        occupation: form.occupation || null,
        education: form.education || null,
        notes: form.notes || null,
        photo: form.profileImage || null,
        email: form.email || null,
        phone: form.phone || null,
        profileImage: form.profileImage || null,
        visibility: form.visibility,
        hideDateOfBirth: form.hideDateOfBirth,
        hidePhone: form.hidePhone,
        hideEmail: form.hideEmail,
        hideAddress: form.hideAddress,
        hideDocuments: form.hideDocuments,
        hideProfile: form.hideProfile,
        confirmPossibleDuplicate: lifecycleCheck.confirmPossibleDuplicate
      });
      setMessage(`Created person ${response.data.firstName} ${response.data.lastName}`);
      setForm({
        firstName: '',
        middleName: '',
        lastName: '',
        gender: 1,
        isAlive: true,
        isDeceased: false,
        dateOfBirth: '',
        dateOfBirthPrecision: 0,
        placeOfBirth: '',
        dateOfDeath: '',
        dateOfDeathPrecision: 0,
        placeOfDeath: '',
        biography: '',
        occupation: '',
        education: '',
        notes: '',
        email: '',
        phone: '',
        profileImage: '',
        visibility: 2,
        hideDateOfBirth: false,
        hidePhone: false,
        hideEmail: false,
        hideAddress: false,
        hideDocuments: false,
        hideProfile: false
      });
      setImagePreview('');
      await loadPersons(selectedFamily.id);
    } catch (error: any) {
      const apiMessage = error?.response?.data?.message ?? error?.response?.data?.title;
      setMessage(apiMessage ?? 'Unable to create person. Please verify your input and permissions.');
    }
  };

  const updatePerson = async () => {
    if (!selectedPerson || !selectedFamily) return;

    try {
      const lifecycleCheck = await confirmLifecycleWarnings(selectedPerson.id);
      if (!lifecycleCheck) return;
      await apiClient.put(`/Persons/${selectedPerson.id}`, {
        familyId: selectedFamily.id,
        firstName: form.firstName,
        middleName: form.middleName || null,
        lastName: form.lastName,
        gender: form.gender,
        isAlive: form.isAlive,
        isDeceased: form.isDeceased,
        dateOfBirth: toUtcDate(form.dateOfBirth) ?? null,
        dateOfBirthPrecision: form.dateOfBirthPrecision,
        placeOfBirth: form.placeOfBirth || null,
        dateOfDeath: toUtcDate(form.dateOfDeath) ?? null,
        dateOfDeathPrecision: form.dateOfDeathPrecision,
        placeOfDeath: form.placeOfDeath || null,
        biography: form.biography || null,
        occupation: form.occupation || null,
        education: form.education || null,
        notes: form.notes || null,
        photo: form.profileImage || null,
        email: form.email || null,
        phone: form.phone || null,
        profileImage: form.profileImage || null,
        visibility: form.visibility,
        hideDateOfBirth: form.hideDateOfBirth,
        hidePhone: form.hidePhone,
        hideEmail: form.hideEmail,
        hideAddress: form.hideAddress,
        hideDocuments: form.hideDocuments,
        hideProfile: form.hideProfile,
        confirmPossibleDuplicate: lifecycleCheck.confirmPossibleDuplicate
      });
      setMessage(`Updated person ${form.firstName} ${form.lastName}`);
      await loadPersons(selectedFamily.id);
      resetForm();
      window.location.assign('/tree');
    } catch (error: any) {
      const apiMessage = error?.response?.data?.message ?? error?.response?.data?.title;
      setMessage(apiMessage ?? 'Unable to update person.');
    }
  };

  const resetForm = () => {
    setSelectedPerson(null);
    setForm({
      firstName: '',
      middleName: '',
      lastName: '',
      gender: 1,
      isAlive: true,
      isDeceased: false,
      dateOfBirth: '',
      dateOfBirthPrecision: 0,
      placeOfBirth: '',
      dateOfDeath: '',
      dateOfDeathPrecision: 0,
      placeOfDeath: '',
      biography: '',
      occupation: '',
      education: '',
      notes: '',
      email: '',
      phone: '',
      profileImage: '',
      visibility: 2,
      hideDateOfBirth: false,
      hidePhone: false,
      hideEmail: false,
      hideAddress: false,
      hideDocuments: false,
      hideProfile: false
    });
    setImagePreview('');
    setIsUpdating(false);
  };

  return (
    <PageCard title={t("Person Management")}>
      <Grid2 container spacing={2}>
        <Grid2 size={{ xs: 12, md: 6 }}>
          <Stack spacing={2}>
            <Typography variant="h6">{isUpdating ? 'Update Person' : 'Create New Person'}</Typography>
            <Autocomplete
              options={families}
              value={selectedFamily}
              onChange={(_, value) => handleSelectFamily(value)}
              getOptionLabel={(option) => option.familyName}
              isOptionEqualToValue={(option, value) => option.id === value.id}
              renderInput={(params) => <TextField {...params} label={t("Family Name")} fullWidth />}
            />
            {selectedFamily && !isUpdating && (
              <Autocomplete
                options={persons}
                value={selectedPerson}
                onChange={(_, value) => handleSelectPerson(value)}
                getOptionLabel={(option) => `${option.firstName} ${option.lastName}`.trim()}
                isOptionEqualToValue={(option, value) => option.id === value.id}
                renderInput={(params) => <TextField {...params} label={t("Select Person to Update")} fullWidth />}
              />
            )}
            <TextField label={t("First Name")} value={form.firstName} onChange={(e) => setForm({ ...form, firstName: e.target.value })} fullWidth />
            <TextField label={t("Middle Name")} value={form.middleName} onChange={(e) => setForm({ ...form, middleName: e.target.value })} fullWidth />
            <TextField label={t("Last Name")} value={form.lastName} onChange={(e) => setForm({ ...form, lastName: e.target.value })} fullWidth />
            <TextField
              select
              label={t("Gender")}
              value={form.gender}
              onChange={(e) => setForm({ ...form, gender: Number(e.target.value) })}
              fullWidth
            >
              <MenuItem value={0}>{t("Unknown")}</MenuItem>
              <MenuItem value={1}>{t("Male")}</MenuItem>
              <MenuItem value={2}>{t("Female")}</MenuItem>
              <MenuItem value={3}>{t("Other")}</MenuItem>
            </TextField>
            <TextField
              type="date"
              label={t("Date of Birth")}
              value={form.dateOfBirth}
              onChange={(e) => setForm({ ...form, dateOfBirth: e.target.value })}
              fullWidth
              InputLabelProps={{ shrink: true }}
            />
            <TextField
              select
              label={t("Birth date precision")}
              value={form.dateOfBirthPrecision}
              onChange={(e) => setForm({ ...form, dateOfBirthPrecision: Number(e.target.value) })}
              fullWidth
            >
              <MenuItem value={0}>{t("Exact")}</MenuItem>
              <MenuItem value={1}>{t("Month and year")}</MenuItem>
              <MenuItem value={2}>{t("Year only")}</MenuItem>
              <MenuItem value={3}>{t("Approximate")}</MenuItem>
              <MenuItem value={4}>{t("Unknown")}</MenuItem>
            </TextField>
            <TextField
              label={t("Age")}
              value={selectedPerson?.age ?? calculateAgeFromDob(form.dateOfBirth)}
              InputProps={{ readOnly: true }}
              fullWidth
              helperText={form.dateOfBirth ? 'Calculated from DOB and today\'s date' : 'Add a DOB to calculate age'}
            />
            <Stack direction={{ xs: 'column', sm: 'row' }} spacing={2}>
              <TextField type="date" label={t("Date of Death")} value={form.dateOfDeath} onChange={(e) => setForm({ ...form, dateOfDeath: e.target.value })} InputLabelProps={{ shrink: true }} fullWidth />
            </Stack>
            <TextField
              select
              label={t("Death date precision")}
              value={form.dateOfDeathPrecision}
              onChange={(e) => setForm({ ...form, dateOfDeathPrecision: Number(e.target.value) })}
              fullWidth
            >
              <MenuItem value={0}>{t("Exact")}</MenuItem>
              <MenuItem value={1}>{t("Month and year")}</MenuItem>
              <MenuItem value={2}>{t("Year only")}</MenuItem>
              <MenuItem value={3}>{t("Approximate")}</MenuItem>
              <MenuItem value={4}>{t("Unknown")}</MenuItem>
            </TextField>
            {!form.dateOfDeath && (
              <FormControlLabel
                control={<Switch checked={form.isDeceased} onChange={(e) => setForm({ ...form, isDeceased: e.target.checked })} />}
                label={t("Deceased (date unknown)")}
              />
            )}
            <TextField label={t("Birth Place")} value={form.placeOfBirth} onChange={(e) => setForm({ ...form, placeOfBirth: e.target.value })} fullWidth />
            <TextField label={t("Death Place")} value={form.placeOfDeath} onChange={(e) => setForm({ ...form, placeOfDeath: e.target.value })} fullWidth />
            <TextField label={t("Occupation")} value={form.occupation} onChange={(e) => setForm({ ...form, occupation: e.target.value })} fullWidth />
            <TextField label={t("Education")} value={form.education} onChange={(e) => setForm({ ...form, education: e.target.value })} fullWidth />
            <TextField label={t("Biography")} value={form.biography} onChange={(e) => setForm({ ...form, biography: e.target.value })} fullWidth multiline minRows={3} />
            <TextField label={t("Notes")} value={form.notes} onChange={(e) => setForm({ ...form, notes: e.target.value })} fullWidth multiline minRows={2} />
            <TextField
              label={t("Email")}
              type="email"
              value={form.email}
              onChange={(e) => setForm({ ...form, email: e.target.value })}
              fullWidth
            />
            <TextField
              label={t("Phone")}
              value={form.phone}
              onChange={(e) => setForm({ ...form, phone: e.target.value })}
              fullWidth
            />
            <TextField
              label={t("Profile Image URL")}
              value={form.profileImage}
              onChange={(e) => {
                setForm({ ...form, profileImage: e.target.value });
                setImagePreview(e.target.value);
              }}
              fullWidth
              placeholder={t("https://example.com/image.jpg")}
            />
            <Stack direction="row" spacing={2} alignItems="center">
              <Button variant="outlined" component="label" fullWidth>
                Browse Image
                <input
                  type="file"
                  accept="image/*"
                  hidden
                  onChange={handleImageSelect}
                />
              </Button>
              {imagePreview && (
                <Avatar
                  src={imagePreview}
                  sx={{ width: 80, height: 80 }}
                  alt="Profile Preview"
                />
              )}
            </Stack>
            <TextField select label={t("Person visibility")} value={form.visibility} onChange={(e) => setForm({ ...form, visibility: Number(e.target.value) })} fullWidth>
              <MenuItem value={1}>{t("Public")}</MenuItem>
              <MenuItem value={2}>{t("Family Only")}</MenuItem>
              <MenuItem value={3}>{t("Restricted")}</MenuItem>
              <MenuItem value={4}>{t("Private")}</MenuItem>
            </TextField>
            <Stack direction={{ xs: 'column', sm: 'row' }} useFlexGap flexWrap="wrap">
              <FormControlLabel control={<Switch checked={form.hideDateOfBirth} onChange={(e) => setForm({ ...form, hideDateOfBirth: e.target.checked })} />} label={t("Hide DOB")} />
              <FormControlLabel control={<Switch checked={form.hidePhone} onChange={(e) => setForm({ ...form, hidePhone: e.target.checked })} />} label={t("Hide phone")} />
              <FormControlLabel control={<Switch checked={form.hideEmail} onChange={(e) => setForm({ ...form, hideEmail: e.target.checked })} />} label={t("Hide email")} />
              <FormControlLabel control={<Switch checked={form.hideAddress} onChange={(e) => setForm({ ...form, hideAddress: e.target.checked })} />} label={t("Hide address")} />
              <FormControlLabel control={<Switch checked={form.hideDocuments} onChange={(e) => setForm({ ...form, hideDocuments: e.target.checked })} />} label={t("Hide documents")} />
              <FormControlLabel control={<Switch checked={form.hideProfile} onChange={(e) => setForm({ ...form, hideProfile: e.target.checked })} />} label={t("Hide profile")} />
            </Stack>
            <Stack direction="row" spacing={1}>
              {isUpdating ? (
                <>
                  <Button variant="contained" color="success" onClick={updatePerson} fullWidth>{t("Update Person")}</Button>
                  <Button variant="outlined" onClick={resetForm}>{t("Cancel")}</Button>
                </>
              ) : (
                <Button variant="contained" onClick={createPerson} fullWidth>{t("Create Person")}</Button>
              )}
            </Stack>
          </Stack>
        </Grid2>
        <Grid2 size={{ xs: 12, md: 6 }}>
          {message && <Typography color={message.includes('Unable') ? 'error' : 'success'}>{message}</Typography>}
        </Grid2>
      </Grid2>
    </PageCard>
  );
}
