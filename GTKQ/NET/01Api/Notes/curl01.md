# Using CURL command to add a record
`curl -X POST http://localhost:5199/applications -H "Content-Type: application/json" -d '{"company":"Norg","role":".NET Developer","appliedOn":"2026-12-23T00:00:00"}'`

`-X POST`: to set the HTTP method which is GET by default.
`-d`: to set the data or the request body. Using this flag automatically switches the call to POST method, so `-X POST` is just for being explicit.
`-H`: to add a header.