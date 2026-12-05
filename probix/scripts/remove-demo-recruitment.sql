-- Removes the sample recruitment data created by DemoRecruitmentSeeder (everything tagged JC-DEMO-*).
BEGIN TRAN;
DECLARE @c TABLE (id INT);
INSERT @c SELECT c.id FROM candidates c JOIN job_circulars j ON j.id = c.job_circular_id WHERE j.code LIKE 'JC-DEMO-%';
DELETE FROM email_intake_log WHERE message_id LIKE 'demo-msg-%';
DELETE FROM candidate_letters WHERE candidate_id IN (SELECT id FROM @c);
DELETE FROM candidate_messages WHERE candidate_id IN (SELECT id FROM @c);
DELETE FROM candidate_steps WHERE candidate_id IN (SELECT id FROM @c);
DELETE FROM candidates WHERE id IN (SELECT id FROM @c);
DELETE FROM hiring_steps WHERE job_circular_id IN (SELECT id FROM job_circulars WHERE code LIKE 'JC-DEMO-%');
DELETE FROM job_circulars WHERE code LIKE 'JC-DEMO-%';
COMMIT;
