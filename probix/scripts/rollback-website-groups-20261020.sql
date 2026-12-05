-- Puts the Website sidebar back as it was before WebsiteGroupsSeeder ran (20 Oct 2026): one "Site Setup" group, "Properties & Projects", "Guides & Services" ...
-- and removes the seven "... Texts" screens and the full-access grants for the administrator roles.
-- Needs bak3_menus_20261020, bak3_menu_permission_20261020, bak3_menu_group_20261020.
-- Also remove WebsiteGroupsSeeder from DbSeeder.SeedAsync before the next probix start, or it applies the change again.
BEGIN TRAN;
DELETE FROM menu_permission WHERE menu_id IN (SELECT Id FROM menus WHERE Id NOT IN (SELECT Id FROM bak3_menus_20261020));
DELETE FROM menus WHERE Id NOT IN (SELECT Id FROM bak3_menus_20261020);
SET IDENTITY_INSERT menu_group ON;
INSERT INTO menu_group (Id, name, serial_no, icon, content_key) SELECT Id, name, serial_no, icon, content_key FROM bak3_menu_group_20261020 b WHERE b.Id NOT IN (SELECT Id FROM menu_group);
SET IDENTITY_INSERT menu_group OFF;
UPDATE m SET m.group_id = b.group_id, m.serial_no = b.serial_no FROM menus m JOIN bak3_menus_20261020 b ON b.Id = m.Id;
UPDATE p SET p.is_read = b.is_read, p.is_write = b.is_write, p.is_delete = b.is_delete, p.is_print = b.is_print FROM menu_permission p JOIN bak3_menu_permission_20261020 b ON b.Id = p.Id;
UPDATE g SET g.name = b.name, g.serial_no = b.serial_no, g.icon = b.icon FROM menu_group g JOIN bak3_menu_group_20261020 b ON b.Id = g.Id;
DELETE FROM menu_group WHERE Id NOT IN (SELECT Id FROM bak3_menu_group_20261020);
COMMIT;
