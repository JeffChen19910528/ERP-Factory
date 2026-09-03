/** Mirrors ERP.Modules.Finance.Application.FixedAssets.Dtos (backend is the source of truth). */
export type AssetClass =
  | 'Land'
  | 'Building'
  | 'Machinery'
  | 'Vehicle'
  | 'FurnitureAndFixture'
  | 'ComputerAndIT'
  | 'Intangible'
  | 'Other'

export const ASSET_CLASSES: AssetClass[] = [
  'Land',
  'Building',
  'Machinery',
  'Vehicle',
  'FurnitureAndFixture',
  'ComputerAndIT',
  'Intangible',
  'Other'
]

export type AssetCategoryStatus = 'Active' | 'Inactive'

export const ASSET_CATEGORY_STATUSES: AssetCategoryStatus[] = ['Active', 'Inactive']

export interface AssetCategoryDto {
  id: string
  categoryCode: string
  categoryName: string
  assetClass: AssetClass
  assetAccountId: string
  accumulatedDepreciationAccountId?: string | null
  depreciationExpenseAccountId?: string | null
  defaultUsefulLifeMonths?: number | null
  status: AssetCategoryStatus
}

export interface CreateAssetCategoryRequest {
  categoryCode: string
  categoryName: string
  assetClass: AssetClass
  assetAccountId: string
  accumulatedDepreciationAccountId?: string | null
  depreciationExpenseAccountId?: string | null
  defaultUsefulLifeMonths?: number | null
}

export interface UpdateAssetCategoryRequest {
  categoryName: string
  assetClass: AssetClass
  assetAccountId: string
  accumulatedDepreciationAccountId?: string | null
  depreciationExpenseAccountId?: string | null
  defaultUsefulLifeMonths?: number | null
}
