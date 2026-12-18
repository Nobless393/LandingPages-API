import { apiFetch } from './client'
import type {
  AssignUserToLeadRequest,
  AuthResponse,
  CampaignDto,
  CampaignRequest,
  CampaignResponse,
  CatalogItem,
  CookiesRequest,
  LandingFields,
  LandingProd,
  LandingResponse,
  LeadDto,
  LeadRequest,
  LeadResponse,
  LeadStatusHistoryRequest,
  LeadStatusHistoryVm,
  LeadTempDto,
  ProductVm,
  RegisterUserRequest,
  RegisterUserResponse,
  RoleResponse,
  UpdateUserRequest,
  UserResponse,
} from './types'

const enc = encodeURIComponent

// Auth
export const login = (userName: string, password: string) =>
  apiFetch<AuthResponse>('/api/v1/auth/login', { method: 'POST', auth: 'none', body: { userName, password } })
export const changePassword = (currentPassword: string, newPassword: string) =>
  apiFetch<void>('/api/v1/auth/change-password', { method: 'POST', body: { currentPassword, newPassword } })

// Productos
export const getProducts = () => apiFetch<ProductVm[]>('/api/v1/product/getproducts')
export const addProduct = (name: string) => apiFetch<ProductVm>('/api/v1/product/', { method: 'POST', body: { name } })

// Campañas
export const getCampaigns = () => apiFetch<CampaignDto[]>('/api/v1/campaign/getcampaigns')
export const addCampaign = (req: CampaignRequest) =>
  apiFetch<number>('/api/v1/campaign/addcampaign', { method: 'POST', body: req })
export const updateCampaign = (id: number, req: CampaignRequest) =>
  apiFetch<CampaignResponse>(`/api/v1/campaign/${id}`, { method: 'PUT', body: req })
export const deleteCampaign = (id: number) => apiFetch<void>(`/api/v1/campaign/${id}`, { method: 'DELETE' })

// Landings (panel)
export function landingFormData(f: LandingFields): FormData {
  const fd = new FormData()
  fd.append('TemplateName', f.templateName)
  fd.append('Title', f.title)
  fd.append('Description', f.description)
  fd.append('FormDefinitionJson', f.formDefinitionJson)
  fd.append('State', String(f.state))
  fd.append('CampaignId', String(f.campaignId))
  if (f.image) fd.append('Image', f.image)
  return fd
}
export const getLandings = () => apiFetch<LandingProd[]>('/api/v1/landing/getlandings')
export const getLandingAdmin = (id: string) => apiFetch<LandingProd>(`/api/v1/landing/${id}`)
export const addLanding = (f: LandingFields) =>
  apiFetch<LandingResponse>('/api/v1/landing/addlanding', { method: 'POST', body: landingFormData(f) })
export const updateLanding = (id: string, f: LandingFields) =>
  apiFetch<LandingResponse>(`/api/v1/landing/${id}`, { method: 'PUT', body: landingFormData(f) })
export const setLandingVisibility = (id: string, isVisible: boolean) =>
  apiFetch<unknown>(`/api/v1/landingPW/${id}`, { method: 'PUT', body: { isVisible } })
export const deleteLanding = (id: string) => apiFetch<void>(`/api/v1/landing/${id}`, { method: 'DELETE' })

// Landing pública (API key)
export const getPublicLandingById = (id: string) =>
  apiFetch<LandingProd>(`/api/v1/landing/${enc(id)}`, { auth: 'apiKey' })
export const getPublicLandingByProduct = (productName: string) =>
  apiFetch<LandingProd>(`/api/v1/landing/landing-by-product/${enc(productName)}`, { auth: 'apiKey' })
export const addLead = (req: LeadRequest) =>
  apiFetch<LeadResponse>('/api/v1/lead/addlead', { method: 'POST', auth: 'apiKey', body: req })
export const registerCookie = (req: CookiesRequest) =>
  apiFetch<void>('/api/v1/cookies/register-cookie', { method: 'POST', auth: 'apiKey', body: req })

// Catálogos (API key en la landing; también valen con sesión)
export const getCountries = () => apiFetch<CatalogItem[]>('/api/v1/master/countries', { auth: 'apiKey' })
export const getCities = (countryId: string) =>
  apiFetch<CatalogItem[]>(`/api/v1/master/cities?countryId=${enc(countryId)}`, { auth: 'apiKey' })
export const getIdTypes = () => apiFetch<CatalogItem[]>('/api/v1/master/identificationtype', { auth: 'apiKey' })

// Leads
export const getLeads = () => apiFetch<LeadDto[]>('/api/v1/lead/getleads')
export const getLeadsAssignedTo = (userId: string) => apiFetch<LeadTempDto[]>(`/api/v1/lead/assigned/${userId}`)
export const getLeadById = (leadId: string) => apiFetch<LeadTempDto>(`/api/v1/lead/${leadId}`)
export const assignLead = (req: AssignUserToLeadRequest) =>
  apiFetch<string>('/api/v1/lead/assign-user', { method: 'PUT', body: req })
export const getLeadHistory = (leadId: string) => apiFetch<LeadStatusHistoryVm[]>(`/api/v1/leadstatushistory/${leadId}`)
export const addLeadHistory = (req: LeadStatusHistoryRequest) =>
  apiFetch<number>('/api/v1/leadstatushistory/handlingLead', { method: 'POST', body: req })

// Usuarios y roles (Admin: cualquier rol; Manager: solo Agent, lo valida la API)
export const getUsers = () => apiFetch<UserResponse[]>('/api/v1/user/getallusers')
export const getRoles = () => apiFetch<RoleResponse[]>('/api/v1/role/getroles')
export const registerUser = (req: RegisterUserRequest) =>
  apiFetch<RegisterUserResponse>('/api/v1/user/registeruser', { method: 'POST', body: req })
export const updateUser = (req: UpdateUserRequest) =>
  apiFetch<unknown>('/api/v1/user/updateuser', { method: 'PUT', body: req })
