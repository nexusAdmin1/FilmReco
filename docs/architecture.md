# Architecture

## Backend (`backend/`)

```
Api ──► Application ──► Domain
 │           ▲
 └──► Infrastructure (implémente les interfaces d'Application)
```

| Projet | Rôle | Dépend de |
|---|---|---|
| `FilmReco.Domain` | Entités et moteur de score (profil de goût, affinité). Code pur, testable sans rien. | rien |
| `FilmReco.Application` | Cas d'usage, un dossier par fonctionnalité. Déclare les interfaces (`ICurrentUser`, `ILetterboxdSource`, `IFilmCatalog`). | Domain |
| `FilmReco.Infrastructure` | EF Core + SQLite, lecture du ZIP Letterboxd, client TMDB + cache. | Application |
| `FilmReco.Api` | Minimal API : un fichier d'endpoints par fonctionnalité, sécurité HTTP. | Application, Infrastructure |

Le domaine ne connaît ni EF Core, ni TMDB, ni Letterboxd : c'est garanti par les références de projet
(`FilmReco.Domain.csproj` n'en a aucune).

### Ce qui est déjà en place (étape 1)

- **Paquets centralisés** : versions dans `Directory.Packages.props`, options communes dans `Directory.Build.props`
  (nullable, analyseurs, warnings traités comme erreurs).
- **Utilisateur** : `ICurrentUser` renvoie un utilisateur fixe (`FixedCurrentUser`) ; toute donnée utilisateur portera un `UserId`.
- **Erreurs** : ProblemDetails (RFC 9457), sans stack trace.
- **CORS** : seulement les origines listées dans `Cors:AllowedOrigins`.
- **Rate limiting** : fenêtre fixe par IP (`RateLimiting:PermitPerMinute`).
- **En-têtes** : `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, pas d'en-tête `Server`.
- **OpenAPI** : `/openapi/v1.json` et l'interface Scalar sur `/scalar` (dev uniquement).
- **Tests** : xUnit v3 sur Microsoft.Testing.Platform.

## Frontend (`frontend/src/`)

| Dossier | Rôle | Équivalent Angular |
|---|---|---|
| `app/` | Routeur, providers (TanStack Query, Motion), layout global | `AppModule` / `app.config.ts` + `app.routes.ts` |
| `features/<nom>/` | Une fonctionnalité : `components/`, `hooks/`, `api.ts`, `types.ts`, exportée par `index.ts` | un module / dossier de feature |
| `components/ui/` | Composants shadcn/ui (copiés, modifiables) | une lib de composants |
| `components/layout/`, `components/film/` | Composants partagés | composants `shared/` |
| `lib/` | Client API typé, utilitaires | services `core/` |
| `styles/` | Thème Tailwind (variables CSS) | `styles.scss` |

Règle : **une feature n'importe jamais depuis une autre feature**. Elle est vérifiée par `npm run lint`.

### Repères pour un dev Angular

- **Composant** = une fonction qui renvoie du JSX. Pas de décorateur, pas de module.
- **Services HTTP + RxJS** → **TanStack Query** : `useQuery` pour lire (cache, rechargement, états loading/error),
  `useMutation` pour écrire. Voir `app/layout/ApiStatus.tsx`.
- **Client HTTP** : `lib/api/client.ts`, typé à partir de l'OpenAPI du backend (`npm run api:generate`), comme un client NSwag.
- **Routes** : `app/router.tsx` ; chaque page est chargée à la demande (`lazy`), comme `loadComponent`.
