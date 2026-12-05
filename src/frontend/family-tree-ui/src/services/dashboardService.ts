import { apiClient } from './apiClient';

type EventMetric = {
  date: string;
  count: number;
};

export type DashboardBucket = {
  label: string;
  count: number;
};

export type DashboardLocation = {
  locationName: string;
  locationType?: string;
  latitude: number;
  longitude: number;
  count: number;
};

export type DashboardMetrics = {
  birthday: EventMetric;
  wedding: EventMetric;
  outing: EventMetric;
  functions: EventMetric;
  totalFamilyMembers: number;
  livingMembers: number;
  deceasedMembers: number;
  generations: number;
  countries: number;
  cities: number;
  families: number;
  membersByGeneration: DashboardBucket[];
  membersByGender: DashboardBucket[];
  membersByCountry: DashboardBucket[];
  membersByCity: DashboardBucket[];
  birthsByYear: DashboardBucket[];
  deathsByYear: DashboardBucket[];
  familyGrowth: DashboardBucket[];
  migrationMap: DashboardLocation[];
};

const EMPTY_METRICS: DashboardMetrics = {
  birthday: { date: '--', count: 0 },
  wedding: { date: '--', count: 0 },
  outing: { date: '--', count: 0 },
  functions: { date: '--', count: 0 }
  , totalFamilyMembers: 0,
  livingMembers: 0,
  deceasedMembers: 0,
  generations: 0,
  countries: 0,
  cities: 0,
  families: 0,
  membersByGeneration: [],
  membersByGender: [],
  membersByCountry: [],
  membersByCity: [],
  birthsByYear: [],
  deathsByYear: [],
  familyGrowth: [],
  migrationMap: []
};

type DashboardMetricApi = {
  date?: string | null;
  count: number;
};

type DashboardMetricsApi = {
  birthday?: DashboardMetricApi;
  wedding?: DashboardMetricApi;
  outing?: DashboardMetricApi;
  functions?: DashboardMetricApi;
  totalFamilyMembers?: number;
  livingMembers?: number;
  deceasedMembers?: number;
  generations?: number;
  countries?: number;
  cities?: number;
  families?: number;
  membersByGeneration?: DashboardBucket[];
  membersByGender?: DashboardBucket[];
  membersByCountry?: DashboardBucket[];
  membersByCity?: DashboardBucket[];
  birthsByYear?: DashboardBucket[];
  deathsByYear?: DashboardBucket[];
  familyGrowth?: DashboardBucket[];
  migrationMap?: DashboardLocation[];
};

function mapMetric(input?: DashboardMetricApi): EventMetric {
  return {
    date: input?.date ?? '--',
    count: input?.count ?? 0
  };
}

export async function fetchDashboardMetrics(): Promise<DashboardMetrics> {
  try {
    const response = await apiClient.get<DashboardMetricsApi>('/Dashboard/metrics');
    const data = response.data;

    return {
      birthday: mapMetric(data.birthday),
      wedding: mapMetric(data.wedding),
      outing: mapMetric(data.outing),
      functions: mapMetric(data.functions)
      , totalFamilyMembers: data.totalFamilyMembers ?? 0,
      livingMembers: data.livingMembers ?? 0,
      deceasedMembers: data.deceasedMembers ?? 0,
      generations: data.generations ?? 0,
      countries: data.countries ?? 0,
      cities: data.cities ?? 0,
      families: data.families ?? 0,
      membersByGeneration: data.membersByGeneration ?? [],
      membersByGender: data.membersByGender ?? [],
      membersByCountry: data.membersByCountry ?? [],
      membersByCity: data.membersByCity ?? [],
      birthsByYear: data.birthsByYear ?? [],
      deathsByYear: data.deathsByYear ?? [],
      familyGrowth: data.familyGrowth ?? [],
      migrationMap: data.migrationMap ?? []
    };
  } catch {
    return EMPTY_METRICS;
  }
}
