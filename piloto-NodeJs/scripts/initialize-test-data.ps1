# scripts/initialize-test-data.ps1
# Inicializa los datos de prueba en la base de datos

Write-Host "🔄 Inicializando datos de testing..." -ForegroundColor Yellow

# Crear datos de prueba en la base de datos
docker exec piloto-nodejs-mysql-1 mysql -uroot -proot --execute="
USE vacations;

-- Primero eliminar cualquier dato existente para evitar duplicados
DELETE FROM day_slots 
WHERE period_id = UNHEX('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA') 
  AND dept_id = UNHEX('BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB');

DELETE FROM idempotency_keys;
DELETE FROM audit_events;

-- Insertar slots para cada día de prueba (10 slots por día)
INSERT INTO day_slots (id, period_id, dept_id, day, slot_no, status, employee_id, held_until)
SELECT 
    UUID(),
    UNHEX('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA'),
    UNHEX('BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB'),
    CONCAT('2025-10-', LPAD(d.day_num, 2, '0')),
    s.slot_num,
    'AVAILABLE',
    NULL,
    NULL
FROM
    (SELECT 15 AS day_num UNION SELECT 16 UNION SELECT 17 UNION SELECT 18 UNION SELECT 19 
     UNION SELECT 20 UNION SELECT 21 UNION SELECT 22 UNION SELECT 23 UNION SELECT 24) d,
    (SELECT 1 AS slot_num UNION SELECT 2 UNION SELECT 3 UNION SELECT 4 UNION SELECT 5 
     UNION SELECT 6 UNION SELECT 7 UNION SELECT 8 UNION SELECT 9 UNION SELECT 10) s;

-- Verificar que se crearon los slots
SELECT 'Inicialización completada:' as message, 
       COUNT(*) as total_slots 
FROM day_slots 
WHERE period_id = UNHEX('AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA')
  AND dept_id = UNHEX('BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB');
"

Write-Host "✅ Datos inicializados - listos para testing" -ForegroundColor Green