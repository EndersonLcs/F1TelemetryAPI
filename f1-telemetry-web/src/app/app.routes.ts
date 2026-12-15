import { Routes } from '@angular/router';
import { LiveTimingComponent } from './components/live-timing/live-timing';
import { HistoricalArchiveComponent } from './components/historical-archive/historical-archive';
import { FeaturePlaceholderComponent, PlaceholderRouteData } from './components/feature-placeholder/feature-placeholder';

export const routes: Routes = [
  { path: '', redirectTo: 'live', pathMatch: 'full' },
  { path: 'live', component: LiveTimingComponent },
  { path: 'history', component: HistoricalArchiveComponent },
  {
    path: 'track-map',
    component: FeaturePlaceholderComponent,
    data: {
      title: 'Mapa da Pista ao Vivo',
      phase: 'Fase 5 — Em Planejamento',
      description:
        'Acompanhe a posição dos 20 carros em tempo real no traçado do circuito com janela de pit stop e bandeiras.',
      highlights: [
        'Traçado normalizado do circuito em SVG/Canvas com movimento suave em tempo real',
        'Streaming de coordenadas X/Y via Redis + SignalR sem sobrecarregar o PostgreSQL',
        'Sobreposição de janela de pit stop (Pit Window) e alertas de Safety Car / VSC',
      ],
    } satisfies PlaceholderRouteData,
  },
  {
    path: 'championship',
    component: FeaturePlaceholderComponent,
    data: {
      title: 'Mundial ao Vivo (Pilotos & Construtores)',
      phase: 'Fase 4 — Em Planejamento',
      description:
        'Pontuação em tempo real do Campeonato Mundial de Pilotos (WDC) e Construtores (WCC) durante corridas e Sprints.',
      highlights: [
        'Cálculo automático de pontos projetados com base na classificação ao vivo da pista',
        'Variação instantânea de posições e diferença para o líder do campeonato',
        'Simulador de cenários para criação de conteúdo e análises pós-corrida',
      ],
    } satisfies PlaceholderRouteData,
  },
  {
    path: 'analytics',
    component: FeaturePlaceholderComponent,
    data: {
      title: 'Análise Técnica & Gráficos',
      phase: 'Fase 5 — Em Planejamento',
      description:
        'Gráficos interativos de ritmo de corrida, degradação de pneus por stint e comparação direta entre pilotos.',
      highlights: [
        'Curva de ritmo volta a volta comparando múltiplos pilotos',
        'Análise de degradação por composto (Soft, Medium, Hard) e duração de stints',
        'Timeline de pit stops e eventos de direção de prova exportáveis para conteúdo',
      ],
    } satisfies PlaceholderRouteData,
  },
  { path: '**', redirectTo: 'live' },
];
