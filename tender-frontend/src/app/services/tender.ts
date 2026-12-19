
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

  // Detect local development environment
  private isLocal =
    typeof window !== 'undefined' &&
    (
      window.location.hostname === 'localhost' ||
      window.location.hostname === '127.0.0.1'
    );

  // Automatically select backend URL
  private apiUrl = this.isLocal
    ? 'http://localhost:5106/api/tenders'
    : 'https://epc-tender-intelligence.onrender.com/api/tenders';

  getTenders() {
    return this.http.get<TenderData[]>(this.apiUrl);
  }

  searchTenders(keyword: string, industry: string = '') {
    return this.http.get<TenderSearchResult[]>(
      `${this.apiUrl}/search`,
      { params: { keyword, industry } }
    );
  }

  // Get test data from local JSON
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
