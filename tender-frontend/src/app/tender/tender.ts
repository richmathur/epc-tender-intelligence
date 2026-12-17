import { Component, Input, signal } from '@angular/core';
import { OnInit, inject } from '@angular/core';
import { TenderService, TenderData, TenderSearchResult } from '../services/tender';
import { isDevMode } from '@angular/core';
@Component({
  selector: 'app-tender',
  imports: [],
  templateUrl: './tender.html',
  styleUrl: './tender.css',
})
export class Tender implements OnInit {
  readonly isProduction = !isDevMode();
  @Input() searchText = '';
  @Input() selectedState = '';
  selectedTender: any = null;
  tenders: TenderData[] = []; //PAI demo data
  isLoading = signal(false);
  errorMessage = signal('');
  // realTenders: TenderSearchResult[] = []; //  serp api real data
  realTenders = signal<TenderSearchResult[]>([]);
  isSearching = signal(false);
  searchError = signal('');
  hasSearched = signal(false);
  @Input() selectedRegion = '';
  @Input() selectedIndustry = '';
  resultSource = signal<'demo' | 'live'>('live');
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
      },
    });
  }
  searchRealTenders(keyword: string) {
    if (!keyword.trim()) {
      return;
    }

    this.isSearching.set(true);
    this.hasSearched.set(true);
    this.searchError.set('');
    this.realTenders.set([]);

    const searchQuery = [keyword.trim(), this.selectedIndustry, this.selectedRegion]
      .filter(Boolean)
      .join(' ');

    this.tenderService.searchTenders(searchQuery, this.selectedIndustry).subscribe({
      next: (results) => {
        const uniqueResults = results.filter(
          (result, index, array) => array.findIndex((item) => item.link === result.link) === index
        );
        this.resultSource.set('live');
        this.realTenders.set(uniqueResults);
        this.isSearching.set(false);
      },

      error: (err) => {
        console.error('Tender search failed:', err);

        if (err.status === 0) {
          this.searchError.set('Unable to connect to the backend server.');
        } else if (err.status === 429) {
          this.searchError.set('Search limit reached. Please try again later.');
        } else if (err.status === 502) {
          this.searchError.set('The tender search service is temporarily unavailable.');
        } else {
          this.searchError.set('Something went wrong. Please try again.');
        }

        this.isSearching.set(false);
      },
    });
  }
  loadSampleResults() {
    this.tenderService.getSampleSearchResults().subscribe({
      next: (results) => {
        this.resultSource.set('demo');

        this.realTenders.set(results);
      },
      error: (error) => {
        console.error('Sample results failed:', error);
      },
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

  loadAiResults() {
    this.isSearching.set(true);
    this.searchError.set('');
    this.hasSearched.set(true);
    this.resultSource.set('demo');

    this.tenderService.getAiTestResults().subscribe({
      next: (results) => {
        this.realTenders.set(results);
        this.isSearching.set(false);
      },
      error: () => {
        this.searchError.set('AI results load नहीं हो पाए।');
        this.isSearching.set(false);
      },
    });
  }

  loadOfflineSearchResults() {
    this.isSearching.set(true);
    this.searchError.set('');
    this.hasSearched.set(true);
    this.resultSource.set('demo');

    this.tenderService.getOfflineSearchResults().subscribe({
      next: (results) => {
        this.realTenders.set(results);
        this.isSearching.set(false);
      },
      error: () => {
        this.searchError.set('Offline search results load नहीं हुए।');
        this.isSearching.set(false);
      },
    });
  }

  aiFilter = signal('ALL');

  get filteredRealTenders() {
    const filter = this.aiFilter();

    if (filter === 'ALL') {
      return this.realTenders();
    }

    if (filter === 'NOT_ANALYZED') {
      return this.realTenders().filter((result) => !result.aiClassification);
    }

    return this.realTenders().filter((result) => result.aiClassification === filter);
  }
}
