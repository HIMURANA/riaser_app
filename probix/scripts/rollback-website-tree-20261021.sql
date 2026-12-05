-- Puts the sidebar back as it was before WebsiteTreeSeeder ran (the seven "Website: ..." groups, no folders) and removes the five Banners screens.
-- Needs bak4_menus_20261021, bak4_menu_permission_20261021, bak4_menu_group_20261021.
-- Remove WebsiteTreeSeeder from DbSeeder.SeedAsync first, or the next probix start applies it again. (The admin app build also nests the menu by parent_id; the old build still works with the flat list.)
BEGIN TRAN;
DELETE FROM menu_permission WHERE menu_id IN (SELECT Id FROM menus WHERE Id NOT IN (SELECT Id FROM bak4_menus_20261021));
DELETE FROM menus WHERE Id NOT IN (SELECT Id FROM bak4_menus_20261021);
SET IDENTITY_INSERT menu_group ON;
INSERT INTO menu_group (Id, name, serial_no, icon, content_key) SELECT Id, name, serial_no, icon, content_key FROM bak4_menu_group_20261021 b WHERE b.Id NOT IN (SELECT Id FROM menu_group);
SET IDENTITY_INSERT menu_group OFF;
UPDATE m SET m.name = b.name, m.route = b.route, m.icon = b.icon, m.group_id = b.group_id, m.parent_id = b.parent_id, m.serial_no = b.serial_no, m.is_menu = b.is_menu FROM menus m JOIN bak4_menus_20261021 b ON b.Id = m.Id;
UPDATE p SET p.is_read = b.is_read, p.is_write = b.is_write, p.is_delete = b.is_delete, p.is_print = b.is_print FROM menu_permission p JOIN bak4_menu_permission_20261021 b ON b.Id = p.Id;
UPDATE g SET g.name = b.name, g.serial_no = b.serial_no, g.icon = b.icon FROM menu_group g JOIN bak4_menu_group_20261021 b ON b.Id = g.Id;
COMMIT;
