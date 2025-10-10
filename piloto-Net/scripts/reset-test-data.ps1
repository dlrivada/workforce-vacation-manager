# scripts/reset-test-data.ps1
# Resetea todos los datos a estado limpio para testing

Write-Host "🔄 Reseteando datos de testing..." -ForegroundColor Yellow

# Reset completo de base de datos
docker exec piloto-nodejs-mysql-1 mysql -uroot -proot --execute="
USE vacations;
UPDATE day_slots 
SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL 
WHERE period_id = UNHEX('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA') 
  AND dept_id = UNHEX('BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB');

DELETE FROM idempotency_keys;
DELETE FROM audit_events;

SELECT 'Reset completo:' as message, 
       COUNT(*) as available_slots 
FROM day_slots 
WHERE status = 'AVAILABLE' 
  AND period_id = UNHEX('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA');
"

Write-Host "✅ Datos reseteados - listos para testing" -ForegroundColor Green