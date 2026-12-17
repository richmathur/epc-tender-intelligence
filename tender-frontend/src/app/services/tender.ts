import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';

export interface TenderData {
  id: number;
  title: string;
  department: string;
  state: string;
  deadline: string;
}
export interface TenderSearchResult {
  title: string;
  link: string;
  snippet: string;
  relevanceScore: number;
  verificationStatus: string;
  aiClassification?: string;
  issuingAuthority?: string | null;
submissionDeadline?: string | null;
country?: string | null;
officialTenderUrl?: string | null;
isKnownOfficialPortalLink?: boolean;
isTenderAggregator?: boolean;
}

@Injectable({
  providedIn: 'root'
})
export class TenderService {
  private http = inject(HttpClient);

  private apiUrl = 'http://localhost:5106/api/tenders';

  getTenders() {
    return this.http.get<TenderData[]>(this.apiUrl);
  }

searchTenders(keyword: string, industry: string = '') {
  return this.http.get<TenderSearchResult[]>(
    `${this.apiUrl}/search`,
    { params: { keyword, industry } }
  );
}
//get test data of local json
getSampleSearchResults() {
  return this.http.get<TenderSearchResult[]>(
    `${this.apiUrl}/test-search`
  );
}

getAiTestResults() {
  return this.http.get<TenderSearchResult[]>(
    `${this.apiUrl}/test-ai-results`
  );
}
getOfflineSearchResults() {
  return this.http.get<TenderSearchResult[]>(
    `${this.apiUrl}/test-offline-search`
  );
}
}
