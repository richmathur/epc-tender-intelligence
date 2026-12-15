import { Component, Input, signal } from '@angular/core';
import { OnInit, inject } from '@angular/core';
import { TenderService, TenderData } from '../services/tender';

@Component({
  selector: 'app-tender',
  imports: [],
  templateUrl: './tender.html',
  styleUrl: './tender.css',
})
export class Tender implements OnInit {
  @Input() searchText = '';
  @Input() selectedState = '';
  selectedTender: any = null;
  tenders: TenderData[] = [];
  isLoading = signal(false);
  errorMessage = signal('');

  constructor(private tenderService: TenderService) {}

  
ngOnInit() {
  this.isLoading.set(true);
  this.errorMessage.set('');

  this.tenderService.getTenders().subscribe({
    next: (data) => {
      this.tenders = data;
      this.isLoading.set(false);
    },
    error: (error) => {
      console.error('Error loading tenders:', error);
      this.errorMessage.set('Unable to load tenders. Please try again.');
      this.isLoading.set(false);
    }
  });
}


  viewDetails(tender: any) {
    this.selectedTender = tender;
  }

  closeDetails() {
    this.selectedTender = null;
  }

  get filteredTenders() {
    const keyword = this.searchText.toLowerCase();
    const state = this.selectedState.toLowerCase();

    return this.tenders.filter((tender) => {
      const matchesKeyword =
        tender.title.toLowerCase().includes(keyword) ||
        tender.department.toLowerCase().includes(keyword) ||
        tender.state.toLowerCase().includes(keyword);

      const matchesState = !state || tender.state.toLowerCase() === state;

      return matchesKeyword && matchesState;
    });
  }
}
