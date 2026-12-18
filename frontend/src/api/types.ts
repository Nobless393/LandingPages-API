// Espejo de LandingPages.Contracts (la API serializa en camelCase).
// Se respetan los nombres tal cual vienen de la API, incluidas sus erratas.

export type ProductVm = { id: number | null; name: string }

export type CampaignDto = { id: number | null; name: string; isActive: boolean; product: ProductVm | null }
export type CampaignRequest = { name: string; isActive: boolean; productId: number }
export type CampaignResponse = { campaignId: number; name: string; productId: number; isActive: boolean }

export type CampaignNoProdDto = { id: number | null; name: string; isActive: boolean }

export type LandingProd = {
  id: string
  templateName: string
  title: string
  description: string
  image: string | null
  state: boolean
  isVisible: boolean
  formDefinitionJson: string
  campaign: CampaignNoProdDto | null
}

export type LandingResponse = {
  landingId: string
  templateName: string
  title: string
  description: string
  image: string | null
  formDefinitionJson: string
  state: boolean
  isVisbile: boolean // (sic) en la API
  campaignId: number
}

export type LandingFields = {
  templateName: string
  title: string
  description: string
  formDefinitionJson: string
  state: boolean
  campaignId: number
  image?: File | null
}

export type LeadRequest = {
  landingId: string | null
  campaignId: number | null
  assignedTo: string | null
  managementLeadId: number
  responseDataJson: string
  productId: number | null
  hasAcceptedTerms: boolean
}

export type LeadResponse = {
  leadId: string
  landingId: string | null
  campaignId: number | null
  assignedTo: string | null
  mangementLeadId: number
  responseDataJson: string
  productId: number | null
}

type LeadBase = {
  leadId: string
  campaign: { id: number; name: string; isActive: boolean } | null
  assignedTo: string | null
  mangementLeadId: number // (sic) en la API
  managementName: string
  responseDataJson: string
}

export type LeadDto = LeadBase & {
  landing: { id: string | null; templateName: string; title: string; description: string; state: boolean } | null
}

export type LeadTempDto = LeadBase & {
  landing: { id: string | null; templateName: string } | null
  lastModified: string | null
}

/** Lo que pinta la lista de leads: une LeadDto y LeadTempDto. */
export type LeadListItem = LeadBase & {
  landing: { id: string | null; templateName: string; title?: string } | null
  lastModified?: string | null
}

export type LeadStatusHistoryVm = {
  id: number
  leadId: string
  managementLeadId: number
  description: string
  lastModified: string | null
}

export type LeadStatusHistoryRequest = { leadId: string; managementLeadId: number; description: string }

export type AssignUserToLeadRequest = { leadId: string; userId: string }

export type RoleName = { name: string }

export type UserResponse = {
  userId: string
  name: string
  lastName: string
  userName: string
  email: string
  sessionExpiresAt: string | null
  roles: RoleName[]
  isActive: boolean
  campaigns: CampaignDto[]
}

export type AuthResponse = {
  userId: string
  name: string
  lastName: string
  userName: string
  email: string
  accessToken: string
  refreshToken: string
  expiresIn: number
  roles: RoleName[]
  permissions: { moduleName: string; actions: string[] }[]
}

export type CatalogItem = { id: string; value: string }

export type CookiesRequest = {
  accepted: boolean
  screenResolution?: string
  referer?: string
  browser?: string
  os?: string
  device?: string
  sessionId?: string
  timeOnPage?: number
}

export type RoleResponse = { roleId: string; normalizedName: string }

export type RegisterUserRequest = {
  names: string
  lastNames: string
  userName: string
  email: string
  roleId: string
  campaignIds?: number[]
}
export type RegisterUserResponse = { userId: string; userName: string; temporaryPassword: string }

export type UpdateUserRequest = {
  userId: string
  roleId: string
  email: string
  name: string
  lastName: string
  userName: string
  isActive: boolean
  campaignIds: number[] | null
}
