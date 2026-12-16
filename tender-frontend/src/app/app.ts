import { Component, signal } from '@angular/core';

import { Tender } from './tender/tender';
@Component({
  selector: 'app-root',
  imports: [ Tender],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App {
  protected readonly title = signal('tender-frontend');
  searchText = '';
  selectedState = '';
  selectedRegion = '';
  selectedStatus = 'all';
  selectedIndustry = '';

  searchTender(value: string) {
    this.searchText = value.trim();
  }
}
