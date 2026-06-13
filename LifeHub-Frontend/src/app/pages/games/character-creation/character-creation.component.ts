import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { GameService } from '../../../services/game.service';
import { ToastService } from '../../../services/toast.service';
import { CharacterTestQuestion } from '../../../models/game.model';

@Component({
  selector: 'app-character-creation',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.Default,
  imports: [CommonModule, FormsModule],
  templateUrl: './character-creation.component.html',
  styleUrls: ['./character-creation.component.scss']
})
export class CharacterCreationComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);

  questions: CharacterTestQuestion[] = [];
  answers: (number | null)[] = Array(10).fill(null);
  name = '';
  currentQuestion = 0;
  step: 'name' | 'test' | 'creating' | 'done' = 'name';
  loading = false;
  creating = false;

  constructor(
    private gameService: GameService,
    private toast: ToastService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.loading = true;
    this.gameService.getTestQuestions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: q => {
          this.questions = q;
          this.loading = false;
        },
        error: () => {
          this.toast.error('No se pudieron cargar las preguntas.');
          this.loading = false;
        }
      });
  }

  startTest(): void {
    if (this.name.trim().length < 2) {
      this.toast.error('El nombre debe tener al menos 2 caracteres.');
      return;
    }
    this.step = 'test';
  }

  selectOption(optionIndex: number): void {
    this.answers[this.currentQuestion] = optionIndex;
    if (this.currentQuestion < this.questions.length - 1) {
      setTimeout(() => this.currentQuestion++, 250);
    }
  }

  prevQuestion(): void {
    if (this.currentQuestion > 0) this.currentQuestion--;
  }

  get progress(): number {
    const answered = this.answers.filter(a => a !== null).length;
    return Math.round((answered / 10) * 100);
  }

  get allAnswered(): boolean {
    return this.answers.every(a => a !== null);
  }

  createCharacter(): void {
    if (!this.allAnswered) {
      this.toast.error('Responde todas las preguntas antes de continuar.');
      return;
    }
    this.creating = true;
    this.gameService.createCharacter(this.name.trim(), this.answers as number[])
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.step = 'done';
          this.creating = false;
        },
        error: (err) => {
          this.creating = false;
          const msg = err?.error?.message ?? 'No se pudo crear el personaje.';
          this.toast.error(msg);
        }
      });
  }

  goToLobby(): void {
    this.router.navigate(['/games']);
  }
}
