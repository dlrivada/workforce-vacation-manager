# Script para inicializar datos de prueba en la base de datos para los benchmark de la API .NET

# Generamos un UUID para el period_id y dept_id
$periodId = "11111111-1111-1111-1111-111111111111"
$deptId = "22222222-2222-2222-2222-222222222222"

# Definir consulta SQL para crear slots de prueba
$sql = @"
INSERT INTO day_slots (period_id, dept_id, day, slot_no, status)
SELECT 
    UNHEX(REPLACE('$periodId', '-', '')),
    UNHEX(REPLACE('$deptId', '-', '')),
    DATE_ADD('2023-01-01', INTERVAL d.num DAY),
    s.slot_no,
    'AVAILABLE'
FROM 
    (SELECT 0 AS num UNION SELECT 1 UNION SELECT 2 UNION SELECT 3 UNION SELECT 4 
     UNION SELECT 5 UNION SELECT 6 UNION SELECT 7 UNION SELECT 8 UNION SELECT 9) d
CROSS JOIN 
    (SELECT 1 AS slot_no UNION SELECT 2 UNION SELECT 3 UNION SELECT 4 UNION SELECT 5 
     UNION SELECT 6 UNION SELECT 7 UNION SELECT 8 UNION SELECT 9 UNION SELECT 10) s
WHERE NOT EXISTS (
    SELECT 1 
    FROM day_slots ds 
    WHERE ds.day = DATE_ADD('2023-01-01', INTERVAL d.num DAY) 
    AND ds.slot_no = s.slot_no 
    AND ds.period_id = UNHEX(REPLACE('$periodId', '-', ''))
)
LIMIT 100;
"@

# Ejecutar la consulta SQL en el contenedor MySQL
docker exec piloto-net-mysql-1 mysql -u root -proot vacations -e "$sql"

# Verificar los slots creados
docker exec piloto-net-mysql-1 mysql -u root -proot vacations -e "SELECT COUNT(*) AS slots_count FROM day_slots WHERE status = 0;"

Write-Host "Datos de prueba inicializados correctamente para la API .NET"