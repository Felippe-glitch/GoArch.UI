export interface LoginRequest{
    login: string
    password: string
}

export interface AccessTokenResponse{
    accessToken: string
    expiresAt: string 
    tokenType: string
}

export interface User{
    id: string
    username: string
    displayName: string
    email: string
    role: 'User' | 'Admin'
}

