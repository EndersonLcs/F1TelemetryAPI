export interface GrandPrix {
  meetingKey: number;
  seasonYear: number;
  roundNumber: number;
  countryName: string;
  circuitShortName: string;
}

export interface Season {
  year: number;
  grandPrixes: GrandPrix[];
}

export interface Session {
  sessionKey: number;
  meetingKey: number;
  sessionName: string;
  dateStart: string;
}
