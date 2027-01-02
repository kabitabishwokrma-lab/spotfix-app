BEGIN;

INSERT INTO users (id, email, full_name, created_at) VALUES
('20000000-0000-4000-8000-000000000001', 'asha@example.com', 'Asha Example', now() - interval '20 days'),
('20000000-0000-4000-8000-000000000002', 'ben@example.com', 'Ben Example', now() - interval '12 days');

INSERT INTO reports (id, owner_id, category_id, title, description, latitude, longitude, accuracy_metres, created_at, status, reference, submitted_at, version) VALUES
('30000000-0000-4000-8000-000000000001', '20000000-0000-4000-8000-000000000001', '10000000-0000-4000-8000-000000000002', 'Streetlight out on Mill Road', 'The light by the bus stop has been off for a week.', 51.5074, -0.1278, 8, now() - interval '9 days', 'UnderReview', 'SF-' || lpad(nextval('report_references')::text, 6, '0'), now() - interval '9 days', 3),
('30000000-0000-4000-8000-000000000002', '20000000-0000-4000-8000-000000000002', '10000000-0000-4000-8000-000000000001', 'Deep pothole near the school', 'Cars swerve into the other lane to avoid it.', 51.5101, -0.1340, 12, now() - interval '3 days', 'Pending', 'SF-' || lpad(nextval('report_references')::text, 6, '0'), now() - interval '3 days', 2);

INSERT INTO status_history (id, report_id, old_status, new_status, changed_by_id, changed_at) VALUES
('40000000-0000-4000-8000-000000000001', '30000000-0000-4000-8000-000000000001', NULL, 'Pending', '20000000-0000-4000-8000-000000000001', now() - interval '9 days'),
('40000000-0000-4000-8000-000000000002', '30000000-0000-4000-8000-000000000001', 'Pending', 'UnderReview', '20000000-0000-4000-8000-000000000002', now() - interval '7 days'),
('40000000-0000-4000-8000-000000000003', '30000000-0000-4000-8000-000000000002', NULL, 'Pending', '20000000-0000-4000-8000-000000000002', now() - interval '3 days');

COMMIT;
