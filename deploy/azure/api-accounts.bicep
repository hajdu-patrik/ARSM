// Env and secret builders for the API's startup accounts (Bootstrap:Admin, Seed:TestUsers); imported by main.bicep.

@export()
@description('Optional Bootstrap__Admin__* variables: the middle name and phone only when set, one per expertise item.')
func bootstrapAdminOptionalEnv(middleName string, phoneNumber string, expertise array) array => concat(
  empty(middleName) ? [] : [ { name: 'Bootstrap__Admin__MiddleName', value: middleName } ],
  empty(phoneNumber) ? [] : [ { name: 'Bootstrap__Admin__PhoneNumber', value: phoneNumber } ],
  map(range(0, length(expertise)), j => { name: 'Bootstrap__Admin__Expertise__${j}', value: string(expertise[j]) })
)

@export()
@description('One container app secret per Seed:TestUsers entry, holding its password.')
func testUserSecrets(users array) array => map(range(0, length(users)), i => {
  name: 'seed-test-user-${i}-password'
  value: string(users[i].Password)
})

@export()
@description('Seed__TestUsers__{i}__* variables; the password comes from the secret, blank optional fields are left out.')
func testUserEnv(users array) array => flatten(map(range(0, length(users)), i => concat(
  filter([
    { name: 'Seed__TestUsers__${i}__Email', value: string(users[i].Email) }
    { name: 'Seed__TestUsers__${i}__FirstName', value: string(users[i].FirstName) }
    { name: 'Seed__TestUsers__${i}__MiddleName', value: string(users[i].?MiddleName ?? '') }
    { name: 'Seed__TestUsers__${i}__LastName', value: string(users[i].LastName) }
    { name: 'Seed__TestUsers__${i}__PhoneNumber', value: string(users[i].?PhoneNumber ?? '') }
    { name: 'Seed__TestUsers__${i}__Specialization', value: string(users[i].Specialization) }
    { name: 'Seed__TestUsers__${i}__Admin', value: toLower(string(users[i].?Admin ?? false)) }
  ], item => !empty(item.value)),
  [ { name: 'Seed__TestUsers__${i}__Password', secretRef: 'seed-test-user-${i}-password' } ],
  map(range(0, length(users[i].Expertise)), j => { name: 'Seed__TestUsers__${i}__Expertise__${j}', value: string(users[i].Expertise[j]) })
)))
