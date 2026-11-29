# FilmReco

Suggestions de films à partir d'un profil Letterboxd : films non vus classés par affinité,
questionnaire d'humeur, recherche par critères. Voir [`CLAUDE.md`](CLAUDE.md) pour les décisions
et la feuille de route, et [`docs/architecture.md`](docs/architecture.md) pour l'organisation du code.

## Prérequis

- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js 22+](https://nodejs.org/)
- Une clé d'API [TMDB](https://www.themoviedb.org/settings/api) (à partir de l'étape 2)

## Démarrer en dev

Deux terminaux :

```powershell
# 1. Backend : http://localhost:5080 (doc interactive de l'API : http://localhost:5080/scalar)
cd backend
dotnet run --project src/FilmReco.Api
```

```powershell
# 2. Frontend : http://localhost:5173
cd frontend
npm install
npm run dev
```

Le front appelle `/api/...` sur sa propre origine ; Vite relaie ces appels vers le backend
(voir `server.proxy` dans `frontend/vite.config.ts`).

### Clé TMDB

Jamais dans le dépôt ni dans le front. En dev, elle va dans les *user secrets* :

```powershell
cd backend
dotnet user-secrets set "Tmdb:ApiKey" "<votre clé>" --project src/FilmReco.Api
```

En production : variable d'environnement `Tmdb__ApiKey`.

## Commandes utiles

| Où | Commande | Rôle |
|---|---|---|
| `backend/` | `dotnet test` | Tests xUnit (domaine + API) |
| `frontend/` | `npm run lint` | Lint (oxlint), dont la règle « une feature n'importe pas une autre feature » |
| `frontend/` | `npm run typecheck` | Vérification TypeScript |
| `frontend/` | `npm run api:generate` | Régénère le client TypeScript depuis l'OpenAPI (backend lancé) |
| racine | `docker compose up --build` | Tout lancer en conteneurs sur http://localhost:8080 (voir `.env.example`) |

## Composants shadcn/ui

Les composants sont copiés dans `frontend/src/components/ui/`. Pour en ajouter :

```powershell
cd frontend
npx shadcn@latest add dialog
```
