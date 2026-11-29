# FilmReco — suggestion de films à partir d'un profil Letterboxd

## Objectif
Application perso (un seul utilisateur pour l'instant) de suggestion de films basée sur mon profil Letterboxd. Elle doit être très belle, propre, bien organisée et sécurisée, pour pouvoir éventuellement être mise en ligne publiquement plus tard.

### Fonctionnalités
1. **Suggestions** : films non vus, classés par score d'affinité avec mon profil.
2. **Questionnaire** : des questions (humeur, envie…) dont chaque réponse devient un filtre ou un bonus de score, toujours combiné au profil Letterboxd.
3. **Recherche par critères** : durée, genre, décennie, pays, etc., triée par affinité.

Les trois fonctionnalités reposent sur un seul moteur : profil de goût → score d'affinité par film candidat.

## Décisions prises
- **Données Letterboxd** : import du ZIP d'export (Settings > Data) contenant les CSV (ratings, diary, watched, watchlist…). Pas d'API Letterboxd pour l'instant (accès sur demande uniquement) ; on pourra l'ajouter plus tard comme seconde implémentation de `ILetterboxdSource`.
- **Données films** : API TMDB, appelée uniquement depuis le backend, réponses mises en cache en base.
- **Identifiant pivot** : tout est indexé sur l'ID TMDB. À l'import, chaque ligne CSV (titre + année) est résolue vers un film TMDB. Prévoir un écran « films non reconnus » pour corriger à la main.
- **Profil de goût** : poids par genre, réalisateur, décennie, pays, durée, pondérés par mes notes.

## Stack
- **Backend** : ASP.NET Core (Minimal API), EF Core, SQLite (passage à PostgreSQL si mise en ligne).
- **Frontend** : React + TypeScript + Vite (pas Next.js), Tailwind CSS + shadcn/ui, Motion pour les animations, TanStack Query pour les appels API.
- **Contrat** : client TypeScript généré depuis l'OpenAPI du backend.
- **Tests** : xUnit côté backend, le moteur de score testé à fond.

## Structure
```
film-reco/
├── backend/
│   ├── src/
│   │   ├── FilmReco.Domain/           # entités + moteur de score, aucune dépendance
│   │   │   ├── Films/
│   │   │   ├── Library/               # films vus, notes, watchlist
│   │   │   └── Taste/                 # profil de goût, calcul d'affinité
│   │   ├── FilmReco.Application/      # cas d'usage, un dossier par fonctionnalité
│   │   │   ├── Import/
│   │   │   ├── Profile/
│   │   │   ├── Suggestions/
│   │   │   ├── Search/
│   │   │   ├── Quiz/
│   │   │   └── Abstractions/          # ILetterboxdSource, IFilmCatalog, ICurrentUser
│   │   ├── FilmReco.Infrastructure/
│   │   │   ├── Persistence/           # DbContext, configurations, migrations
│   │   │   ├── Letterboxd/            # ZipLetterboxdSource
│   │   │   └── Tmdb/                  # client HTTP + cache
│   │   └── FilmReco.Api/
│   │       └── Endpoints/             # un fichier par fonctionnalité
│   └── tests/
│       ├── FilmReco.Domain.Tests/
│       └── FilmReco.Api.Tests/
├── frontend/
│   └── src/
│       ├── app/                       # routeur, providers, layout global
│       ├── features/                  # import, profile, suggestions, search, quiz
│       │                              # chacune : components/, hooks/, api.ts, types.ts
│       ├── components/
│       │   ├── ui/                    # composants shadcn
│       │   └── film/                  # carte film, affiche, note
│       ├── lib/                       # client API, utilitaires
│       └── styles/
├── docs/
├── .github/workflows/
├── docker-compose.yml
└── README.md
```

## Règles d'architecture
- Dépendances : `Api → Application → Domain` ; `Infrastructure` implémente les interfaces d'`Application`. Le domaine ne connaît ni EF Core, ni TMDB, ni Letterboxd.
- Front : une feature n'importe jamais depuis une autre feature ; le partagé va dans `components/` ou `lib/`.

## Sécurité (à poser dès le départ)
- `UserId` sur toutes les données utilisateur, même en solo. `ICurrentUser` renvoie un utilisateur fixe pour l'instant.
- Secrets hors du dépôt : clé TMDB dans `dotnet user-secrets` en dev, variables d'environnement en prod. Jamais dans le front. Base SQLite et exports ZIP dans le `.gitignore`.
- Upload ZIP : limite de taille (fichier et décompressé), lecture en mémoire sans extraction sur disque, uniquement les CSV attendus par nom exact, parsing avec CsvHelper.
- API : CORS limité à l'origine du front, validation de toutes les entrées, rate limiting, erreurs en ProblemDetails sans stack trace.
- Reviews Letterboxd affichées comme texte, jamais via `dangerouslySetInnerHTML`.
- CI : build, tests, `dotnet list package --vulnerable`, `npm audit`, Dependabot.

## Plus tard (mise en ligne)
- Auth par cookie HttpOnly/SameSite ou connexion déléguée (Google/GitHub).
- PostgreSQL, HTTPS/HSTS, en-têtes de sécurité, suppression de compte (RGPD), vérifier les CGU TMDB pour un usage public.

## Ordre de construction
1. Squelette des deux projets + CI.
2. Import ZIP + matching TMDB + écran « films non reconnus ».
3. Profil de goût (écran d'accueil : genres, réalisateurs, décennies).
4. Recherche filtrée triée par affinité.
5. Suggestions.
6. Questionnaire.

## Préférences
- Je viens du .NET ; je découvre React (je connais Angular par le travail).
- Communiquer en français.
