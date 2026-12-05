# API Sample Requests and Responses

## Login

POST /api/v1.0/Auth/login

Request
```json
{
  "email": "admin@familytree.local",
  "password": "Admin@123"
}
```

Response
```json
{
  "userId": "d3f65af1-4d75-4f8c-b4cf-a51b7d89fcd5",
  "email": "admin@familytree.local",
  "token": "<jwt>",
  "roles": ["Admin"]
}
```

## Create Family

POST /api/v1.0/Families

Request
```json
{
  "familyName": "Johnson Family",
  "description": "Primary branch"
}
```

## Get Family Tree

GET /api/v1.0/Relationships/family/{familyId}/tree

Response
```json
{
  "familyId": "69cf6d77-8ea9-43cf-b705-7dcb6542e69d",
  "nodes": [
    {
      "name": "Michael Johnson",
      "children": [
        {
          "name": "Emma Johnson",
          "children": []
        }
      ]
    }
  ]
}
```

## Upload Document

POST /api/v1.0/Documents/upload

Form fields
- personId: 69cf6d77-8ea9-43cf-b705-7dcb6542e69d
- documentName: birth-certificate.pdf
- documentType: application/pdf
- file: <binary>

Response
```json
{
  "id": "2a540de8-4ee1-412d-89ad-68dfbd2bcfe8",
  "personId": "69cf6d77-8ea9-43cf-b705-7dcb6542e69d",
  "documentName": "birth-certificate.pdf",
  "documentType": "application/pdf",
  "filePath": "https://<storage>/birth-certificate.pdf",
  "uploadedDate": "2026-06-21T05:00:00Z"
}
```
