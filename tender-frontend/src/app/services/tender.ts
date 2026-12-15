import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';

export interface TenderData {
  id: number;
  title: string;
  department: string;
  state: string;
  deadline: string;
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
}
