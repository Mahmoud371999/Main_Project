export interface ApiError {
  code: string;
  message: string;
}

export interface ApiResponse<T> {
  success: boolean;
  data: T | null;
  error: ApiError | null;
}

export type ReaderState = 'Ready' | 'Reading' | 'Disconnected' | 'Error' | 'Unreachable';

export interface ReaderStatus {
  state: ReaderState;
}

export interface MrzFieldValue {
  value: string;
}

export interface DataGroup {
  available: boolean;
  lengthBytes: number;
  raw: string;
}

export interface PassportReadResponse {
  mrz: { line1: string; line2: string };
  dataGroup1: DataGroup;
  dataGroup2: DataGroup;
}

export interface ReaderSelection {
  comPort: string | null;
  smartCardReaderName: string | null;
}

export interface ReaderSettings {
  comPorts: string[];
  smartCardReaders: string[];
  selected: ReaderSelection;
  defaults: ReaderSelection;
}

export interface PhotoResult {
  blob: Blob;
  contentType: string;
}
