import { Component, DestroyRef, OnDestroy, OnInit, inject , ChangeDetectionStrategy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators, FormControl } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Subscription } from 'rxjs';
import { Document, DocumentType } from '../../../models/document.model';
import { ModalComponent } from '../../../components/modal/modal.component';
import { User } from '../../../models/auth.model';
import { AuthService } from '../../../services/auth.service';
import { ConfirmationService } from '../../../services/confirmation.service';
import { DocumentService } from '../../../services/document.service';
import { LayoutHeaderStateService } from '../../../services/layout-header-state.service';

@Component({
  selector: 'app-documents',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.Default,
  imports: [CommonModule, ReactiveFormsModule, RouterLink, ModalComponent],
  templateUrl: './documents-manager.component.html',
  styleUrls: ['./documents-manager.component.scss']
})
export class DocumentsComponent implements OnInit, OnDestroy {
  private readonly destroyRef = inject(DestroyRef);
  documents: Document[] = [];
  createForm!: FormGroup;
  filterForm!: FormGroup;
  canFilterByCreator = false;
  showFiltersDropdown = false;
  loading = false;
  error = '';
  createError = '';
  showForm = false;
  submitted = false;
  serverTotalCount = 0;
  readonly DocumentType = DocumentType;
  readonly pageSizeOptions = [5, 10, 20, 50];
  pageSize = 20;
  pageSizeControl = new FormControl<number>(20, { nonNullable: true });
  currentPage = 1;
  private filterChangesSub?: Subscription;
  private userChangesSub?: Subscription;
  currentUserId: string | null = null;
  private currentUserDisplayName = 'Usuario actual';

  constructor(
    private fb: FormBuilder,
    private authService: AuthService,
    private confirmationService: ConfirmationService,
    private documentService: DocumentService,
    private layoutHeaderStateService: LayoutHeaderStateService
  ) {}

  ngOnInit(): void {
    this.createForm = this.fb.group({
      title: ['', Validators.required],
      description: [''],
      type: [DocumentType.Note],
      content: ['']
    });

    this.filterForm = this.fb.group({
      search: [''],
      creatorName: [''],
      type: ['all'],
      publication: ['all']
    });

    this.filterChangesSub = this.filterForm.valueChanges.subscribe(() => {
      this.currentPage = 1;
    });

    this.userChangesSub = this.authService.getCurrentUser().subscribe((user) => {
      this.currentUserId = user?.id ?? null;
      this.currentUserDisplayName = this.resolveUserDisplayName(user);
      this.canFilterByCreator = this.hasViewAllDocumentsPermission(user);

      if (!this.canFilterByCreator && this.filterForm.get('creatorName')?.value) {
        this.filterForm.patchValue({ creatorName: '' }, { emitEvent: false });
      }
    });

    this.pageSizeControl.valueChanges.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((size) => {
      const parsed = Number(size);
      if (!Number.isFinite(parsed) || parsed <= 0) {
        return;
      }

      this.pageSize = parsed;
      this.currentPage = 1;
      this.loadDocuments();
    });

    this.setHeaderState();
    this.loadDocuments();
  }

  ngOnDestroy(): void {
    this.filterChangesSub?.unsubscribe();
    this.userChangesSub?.unsubscribe();
    this.layoutHeaderStateService.clearOverride();
  }

  onCreate(): void {
    this.submitted = true;
    if (this.createForm.invalid) return;

    this.loading = true;
    this.createError = '';
    this.documentService.createDocument(this.createForm.value).subscribe({
      next: (createdDocument) => {
        this.documents = [createdDocument, ...this.documents];
        this.createForm.reset({ title: '', description: '', content: '', type: DocumentType.Note });
        this.closeForm();
        this.loading = false;
      },
      error: (err) => {
        this.createError = err?.error?.message || 'No se pudo crear el documento.';
        this.loading = false;
      }
    });
  }

  deleteDocument(id: number): void {
    if (!this.confirmationService.confirmDelete('este documento')) {
      return;
    }

    this.loading = true;
    this.error = '';
    this.documentService.deleteDocument(id).subscribe({
      next: () => {
        this.documents = this.documents.filter(doc => doc.id !== id);
        this.loading = false;
      },
      error: () => {
        this.error = 'No se pudo eliminar el documento.';
        this.loading = false;
      }
    });
  }

  downloadDocument(doc: Document): void {
    const content = doc.content ?? '';
    const fileName = this.buildMarkdownFileName(doc.title);
    const blob = new Blob([content], { type: 'text/markdown;charset=utf-8' });
    const objectUrl = URL.createObjectURL(blob);
    const link = document.createElement('a');

    link.href = objectUrl;
    link.download = fileName;
    link.click();

    URL.revokeObjectURL(objectUrl);
  }

  toggleForm(): void {
    this.showForm = true;
  }

  closeForm(): void {
    this.showForm = false;
    this.createError = '';
    this.submitted = false;
  }

  getTypeText(type?: DocumentType | string | number): string {
    return DocumentService.getTypeText(type);
  }

  get filteredDocuments(): Document[] {
    const search = String(this.filterForm?.get('search')?.value ?? '').trim().toLowerCase();
    const creatorName = String(this.filterForm?.get('creatorName')?.value ?? '').trim().toLowerCase();
    const type = String(this.filterForm?.get('type')?.value ?? 'all');
    const publication = String(this.filterForm?.get('publication')?.value ?? 'all');

    return [...this.documents]
      .filter((doc) => {
        if (type !== 'all' && String(doc.type) !== type) {
          return false;
        }

        if (publication === 'public' && !doc.isPublic) {
          return false;
        }

        if (publication === 'private' && doc.isPublic) {
          return false;
        }

        if (this.canFilterByCreator && creatorName) {
          const creatorValue = this.getCreatorName(doc).toLowerCase();
          if (!creatorValue.includes(creatorName)) {
            return false;
          }
        }

        if (!search) {
          return true;
        }

        const searchableFields = [doc.title, doc.description, doc.content]
          .filter(Boolean)
          .join(' ')
          .toLowerCase();

        return searchableFields.includes(search);
      })
      .sort((left, right) => {
        return new Date(right.updatedAt).getTime() - new Date(left.updatedAt).getTime();
      });
  }

  get paginatedDocuments(): Document[] {
    return this.filteredDocuments;
  }

  get totalPages(): number {
    return Math.max(1, Math.ceil(this.serverTotalCount / this.pageSize));
  }

  get normalizedCurrentPage(): number {
    return Math.min(Math.max(this.currentPage, 1), this.totalPages);
  }

  get startItemIndex(): number {
    if (this.serverTotalCount === 0) return 0;
    return (this.normalizedCurrentPage - 1) * this.pageSize + 1;
  }

  get endItemIndex(): number {
    return Math.min(this.normalizedCurrentPage * this.pageSize, this.serverTotalCount);
  }

  get hasActiveFilters(): boolean {
    if (!this.filterForm) {
      return false;
    }

    const { search, creatorName, type, publication } = this.filterForm.getRawValue();
    return !!String(search ?? '').trim()
      || (this.canFilterByCreator && !!String(creatorName ?? '').trim())
      || type !== 'all'
      || publication !== 'all';
  }

  clearFilters(): void {
    this.filterForm.reset({
      search: '',
      creatorName: '',
      type: 'all',
      publication: 'all'
    });
    this.currentPage = 1;
  }

  toggleFiltersDropdown(): void {
    this.showFiltersDropdown = !this.showFiltersDropdown;
  }

  closeFiltersDropdown(): void {
    this.showFiltersDropdown = false;
  }

  goToPreviousPage(): void {
    if (this.normalizedCurrentPage > 1) {
      this.currentPage = this.normalizedCurrentPage - 1;
      this.loadDocuments();
    }
  }

  goToNextPage(): void {
    if (this.normalizedCurrentPage < this.totalPages) {
      this.currentPage = this.normalizedCurrentPage + 1;
      this.loadDocuments();
    }
  }

  getPublicationText(isPublic?: boolean): string {
    return isPublic ? 'Publicado' : 'Privado';
  }

  getCreatorName(doc: Document): string {
    const creatorName = doc.creatorName?.trim();
    if (creatorName) {
      return creatorName;
    }

    const userId = doc.userId;
    if (!userId) {
      return 'Sin usuario';
    }

    if (this.currentUserId && userId === this.currentUserId) {
      return this.currentUserDisplayName;
    }

    return userId;
  }

  private resolveUserDisplayName(user: User | null): string {
    if (!user) {
      return 'Usuario actual';
    }

    const fullName = user.fullName?.trim();
    if (fullName) {
      return fullName;
    }

    return user.email || user.id;
  }

  private buildMarkdownFileName(title?: string): string {
    const normalizedTitle = (title || 'documento')
      .trim()
      .normalize('NFD')
      .replace(/[\u0300-\u036f]/g, '')
      .replace(/[^a-zA-Z0-9-_\s]/g, '')
      .replace(/\s+/g, '-');

    return `${normalizedTitle || 'documento'}.md`;
  }

  private hasViewAllDocumentsPermission(user: User | null): boolean {
    if (!user?.claims?.length) {
      return false;
    }

    return user.claims.includes('permission:documents.view.all');
  }

  private loadDocuments(): void {
    this.loading = true;
    this.error = '';
    this.documentService.getDocumentsPage(this.currentPage, this.pageSize).subscribe({
      next: (result) => {
        this.documents = result.items;
        this.serverTotalCount = result.totalCount;
        this.loading = false;
      },
      error: () => {
        this.error = 'No se pudieron cargar los documentos.';
        this.loading = false;
      }
    });
  }

  private setHeaderState(): void {
    this.layoutHeaderStateService.setOverride({
      actions: [{ label: 'Nuevo documento', variant: 'primary', action: () => this.toggleForm() }]
    });
  }
}
