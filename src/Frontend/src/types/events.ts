export type ZoneDto = {
  id: string;
  name: string;
  price: number;
  capacity: number;
};

export type EventDto = {
  id: string;
  name: string;
  date: string;
  location: string;
  status: string;
  createdAt: string;
  zones: ZoneDto[];
};

export type EventSearchFilters = {
  name?: string;
  location?: string;
  status?: string;
  fromDate?: string;
  toDate?: string;
  zoneName?: string;
};

export type CreateZoneInput = {
  name: string;
  price: number;
  capacity: number;
};

export type CreateEventInput = {
  name: string;
  date: string;
  location: string;
  zones: CreateZoneInput[];
};
