ActiveRecord::Schema[7.1].define(version: 2025_11_28_123456) do

  create_table "users", force: :cascade do |t|
    t.string   "email", null: false
    t.string   "name"
    t.datetime "created_at", null: false
    t.datetime "updated_at", null: false
    t.index ["email"], name: "index_users_on_email", unique: true
  end

  create_table "posts", force: :cascade do |t|
    t.string   "title"
    t.text     "body"
    t.bigint   "user_id", null: false
    t.datetime "created_at", null: false
    t.datetime "updated_at", null: false
    t.index ["user_id"], name: "index_posts_on_user_id"
  end

  add_foreign_key "posts", "users"
end
