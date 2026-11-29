import type { components } from '@/lib/api/schema'

type Schemas = components['schemas']

export type Profile = Schemas['ProfileView']
export type TasteWeight = Schemas['TasteWeightView']
export type FavoriteFilm = Schemas['FavoriteFilm']
export type RatingBucket = Schemas['RatingBucket']
export type Stats = Schemas['StatsView']
export type StatFilm = Schemas['StatFilm']
